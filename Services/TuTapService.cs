using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;

namespace TChuc.Services;

public class TuTapService(TamChucDbContext db, IConfiguration configuration) : ITuTapService
{
    private const string LoaiGoMo = "Gõ mõ";
    private const string LoaiDemTrangHat = "Đếm tràng hạt";
    private static readonly string[] AllLoaiHinh = [LoaiGoMo, LoaiDemTrangHat];

    private const string ActionThamGia = "THAM_GIA";
    private const string ActionChuyenLoaiHinh = "CHUYEN_LOAI_HINH";
    private const string ActionRoiPhien = "ROI_PHIEN";
    private static readonly string[] AllActions = [ActionThamGia, ActionChuyenLoaiHinh, ActionRoiPhien];

    private static readonly object PresenceLock = new();
    private static readonly Dictionary<int, ActivePracticeSession> ActiveSessions = new();
    private static readonly Dictionary<(int UserId, string LoaiHinh), DateTime> LastSavedTimes = new();
    private static readonly TimeZoneInfo VietnamZone = ResolveVietnamTimeZone();

    private readonly double _maxTapsPerSecond = configuration.GetValue<double>("PracticeRules:MaxTapsPerSecond", 15);
    private readonly int _maxTapsWithoutDuration = configuration.GetValue<int>("PracticeRules:MaxTapsWithoutDuration", 20);
    private readonly int _minSessionIntervalSeconds = configuration.GetValue<int>("PracticeRules:MinSessionIntervalSeconds", 5);
    private readonly TimeSpan _presenceTimeout = TimeSpan.FromMinutes(
        Math.Max(1, configuration.GetValue<int>("PracticeRules:PresenceTimeoutMinutes", 60)));
    private readonly int _recentHistoryLimit = Math.Clamp(
        configuration.GetValue<int>("PracticeRules:RecentHistoryLimit", 20), 1, 100);

    public async Task<TuTapServiceResult<ThongKeTuTapResponseDto>> GetThongKeAsync(
        int maNguoiDung,
        string? loaiHinh,
        CancellationToken cancellationToken = default)
    {
        string? normalizedLoaiHinh = null;
        if (!string.IsNullOrWhiteSpace(loaiHinh))
        {
            normalizedLoaiHinh = loaiHinh.Trim();
            if (!IsValidLoaiHinh(normalizedLoaiHinh))
            {
                return TuTapServiceResult<ThongKeTuTapResponseDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    "Giá trị loaiHinh không hợp lệ. Chỉ chấp nhận: \"Gõ mõ\" hoặc \"Đếm tràng hạt\".");
            }
        }

        var query = db.LichsuTutaps
            .AsNoTracking()
            .Where(x => x.MaNguoiDung == maNguoiDung);

        if (normalizedLoaiHinh is not null)
        {
            query = query.Where(x => x.LoaiHinh == normalizedLoaiHinh);
        }

        var groupedStats = await query
            .GroupBy(x => x.LoaiHinh)
            .Select(g => new ThongKeTheoLoaiHinhDto
            {
                LoaiHinh = g.Key,
                SoPhien = g.Count(),
                TongSoLanGoHoacTrangHat = g.Sum(x => (long)x.SoLanGoHoacTrangHat),
                TongThoiLuongPhien = g.Sum(x => (long)(x.ThoiLuongPhien ?? 0))
            })
            .ToListAsync(cancellationToken);

        var targetTypes = normalizedLoaiHinh is not null ? new[] { normalizedLoaiHinh } : AllLoaiHinh;

        var thongKeTheoLoaiHinh = targetTypes
            .Select(type => groupedStats.FirstOrDefault(s => s.LoaiHinh == type) ?? new ThongKeTheoLoaiHinhDto
            {
                LoaiHinh = type,
                SoPhien = 0,
                TongSoLanGoHoacTrangHat = 0,
                TongThoiLuongPhien = 0
            })
            .ToList();

        var lichSuGanDay = await query
            .OrderByDescending(x => x.ThoiGianThucHien)
            .ThenByDescending(x => x.MaTuTap) // <-- Đổi tên khóa chính nếu Entities/LichsuTutap.cs khác
            .Take(_recentHistoryLimit)
            .Select(x => new LichSuTuTapItemDto
            {
                MaLichSuTuTap = x.MaTuTap, // <-- Đổi tên khóa chính nếu Entities/LichsuTutap.cs khác
                MaNguoiDung = x.MaNguoiDung,
                LoaiHinh = x.LoaiHinh,
                SoLanGoHoacTrangHat = x.SoLanGoHoacTrangHat,
                ThoiLuongPhien = x.ThoiLuongPhien,
                ThoiGianThucHien = x.ThoiGianThucHien
            })
            .ToListAsync(cancellationToken);

        return TuTapServiceResult<ThongKeTuTapResponseDto>.Ok(new ThongKeTuTapResponseDto
        {
            TongSoPhien = thongKeTheoLoaiHinh.Sum(x => x.SoPhien),
            TongSoLanGoHoacTrangHat = thongKeTheoLoaiHinh.Sum(x => x.TongSoLanGoHoacTrangHat),
            TongThoiLuongPhien = thongKeTheoLoaiHinh.Sum(x => x.TongThoiLuongPhien),
            ThongKeTheoLoaiHinh = thongKeTheoLoaiHinh,
            LichSuGanDay = lichSuGanDay
        });
    }

    public TuTapServiceResult<DangThucHanhResponseDto> GetDangThucHanh(string? loaiHinh)
    {
        string? normalizedLoaiHinh = null;
        if (!string.IsNullOrWhiteSpace(loaiHinh))
        {
            normalizedLoaiHinh = loaiHinh.Trim();
            if (!IsValidLoaiHinh(normalizedLoaiHinh))
            {
                return TuTapServiceResult<DangThucHanhResponseDto>.Fail(
                    StatusCodes.Status400BadRequest,
                    "Giá trị loaiHinh không hợp lệ. Chỉ chấp nhận: \"Gõ mõ\" hoặc \"Đếm tràng hạt\".");
            }
        }

        lock (PresenceLock)
        {
            CleanupExpiredSessionsLocked(DateTime.UtcNow);
            return TuTapServiceResult<DangThucHanhResponseDto>.Ok(BuildSnapshotLocked(normalizedLoaiHinh));
        }
    }

    public TuTapServiceResult<CapNhatTrangThaiThucHanhResponseDto> CapNhatTrangThaiThucHanh(
        int maNguoiDung,
        CapNhatTrangThaiThucHanhRequestDto? request)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.HanhDong) || string.IsNullOrWhiteSpace(request.LoaiHinh))
        {
            return TuTapServiceResult<CapNhatTrangThaiThucHanhResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Thiếu trường bắt buộc hanhDong hoặc loaiHinh.");
        }

        var action = request.HanhDong.Trim();
        var loaiHinh = request.LoaiHinh.Trim();

        if (!AllActions.Contains(action, StringComparer.Ordinal))
        {
            return TuTapServiceResult<CapNhatTrangThaiThucHanhResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Giá trị hanhDong không hợp lệ. Chỉ chấp nhận: THAM_GIA, CHUYEN_LOAI_HINH, ROI_PHIEN.");
        }

        if (!IsValidLoaiHinh(loaiHinh))
        {
            return TuTapServiceResult<CapNhatTrangThaiThucHanhResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Giá trị loaiHinh không hợp lệ. Chỉ chấp nhận: \"Gõ mõ\" hoặc \"Đếm tràng hạt\".");
        }

        if (action == ActionChuyenLoaiHinh &&
            (string.IsNullOrWhiteSpace(request.LoaiHinhCu) || !IsValidLoaiHinh(request.LoaiHinhCu.Trim())))
        {
            return TuTapServiceResult<CapNhatTrangThaiThucHanhResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Khi hanhDong là CHUYEN_LOAI_HINH, trường loaiHinhCu là bắt buộc và phải là \"Gõ mõ\" hoặc \"Đếm tràng hạt\".");
        }

        DangThucHanhResponseDto snapshot;
        lock (PresenceLock)
        {
            var now = DateTime.UtcNow;
            CleanupExpiredSessionsLocked(now);

            switch (action)
            {
                case ActionThamGia:
                case ActionChuyenLoaiHinh:
                    ActiveSessions[maNguoiDung] = new ActivePracticeSession(loaiHinh, now);
                    break;

                case ActionRoiPhien:
                    ActiveSessions.Remove(maNguoiDung);
                    break;
            }

            snapshot = BuildSnapshotLocked(null);
        }

        return TuTapServiceResult<CapNhatTrangThaiThucHanhResponseDto>.Ok(new CapNhatTrangThaiThucHanhResponseDto
        {
            Message = "Cập nhật trạng thái thực hành thành công",
            TongDangThucHanh = snapshot.TongDangThucHanh,
            ChiTiet = snapshot.ChiTiet,
            ThoiDiemCapNhat = snapshot.ThoiDiemCapNhat
        });
    }

    public async Task<TuTapServiceResult<LuuLichSuTuTapResponseDto>> LuuPhienTuTapAsync(
        int maNguoiDung,
        LuuLichSuTuTapRequestDto? request,
        CancellationToken cancellationToken = default)
    {
        if (request is null)
        {
            return TuTapServiceResult<LuuLichSuTuTapResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Dữ liệu phiên tu tập không được để trống.");
        }

        if (string.IsNullOrWhiteSpace(request.LoaiHinh))
        {
            return TuTapServiceResult<LuuLichSuTuTapResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Trường loaiHinh là bắt buộc.");
        }

        var normalizedLoaiHinh = request.LoaiHinh.Trim();
        var maHoatDong = normalizedLoaiHinh switch
        {
            LoaiGoMo => "GO_MO",
            LoaiDemTrangHat => "DEM_TRANG_HAT",
            _ => null
        };

        if (maHoatDong is null)
        {
            return TuTapServiceResult<LuuLichSuTuTapResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "Giá trị loaiHinh không hợp lệ. Chỉ chấp nhận: \"Gõ mõ\" hoặc \"Đếm tràng hạt\".");
        }

        if (!request.SoLanGoHoacTrangHat.HasValue || request.SoLanGoHoacTrangHat.Value <= 0)
        {
            return TuTapServiceResult<LuuLichSuTuTapResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "soLanGoHoacTrangHat là bắt buộc và phải là số nguyên dương (> 0).");
        }

        if (request.ThoiLuongPhien.HasValue && request.ThoiLuongPhien.Value < 0)
        {
            return TuTapServiceResult<LuuLichSuTuTapResponseDto>.Fail(
                StatusCodes.Status400BadRequest,
                "thoiLuongPhien phải là số nguyên không âm (≥ 0).");
        }

        var soLan = request.SoLanGoHoacTrangHat.Value;
        var thoiLuong = request.ThoiLuongPhien;
        var nowUtc = DateTime.UtcNow;
        var today = GetVietnamToday();

        DateTime? lastSessionTimeUtc;
        lock (PresenceLock)
        {
            lastSessionTimeUtc = LastSavedTimes.TryGetValue((maNguoiDung, normalizedLoaiHinh), out var prev)
                ? prev
                : null;
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var nguoiDung = await db.NguoiDungs
            .FirstOrDefaultAsync(u => u.MaNguoiDung == maNguoiDung, cancellationToken);

        if (nguoiDung is null)
        {
            return TuTapServiceResult<LuuLichSuTuTapResponseDto>.Fail(
                StatusCodes.Status404NotFound,
                "Không tìm thấy người dùng tương ứng trong hệ thống.");
        }

        var lichSuTuTap = new LichsuTutap
        {
            MaNguoiDung = maNguoiDung,
            LoaiHinh = normalizedLoaiHinh,
            SoLanGoHoacTrangHat = soLan,
            ThoiLuongPhien = thoiLuong,
            ThoiGianThucHien = today
        };

        db.LichsuTutaps.Add(lichSuTuTap);

        var quyTac = await db.QuytacCongducs
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.MaHoatDong == maHoatDong, cancellationToken);

        var duocCongDiem = false;
        var diemNhanDuoc = 0;
        string? lyDoKhongCongDiem = null;
        string message;

        if (quyTac is null || !quyTac.TrangThai)
        {
            lyDoKhongCongDiem = "QUY_TAC_NGUNG_HOAT_DONG";
            message = "Đã lưu lịch sử tu tập. Quy tắc tích điểm công đức cho hoạt động này hiện đang ngừng hoạt động";
        }
        else if (IsSpamSession(soLan, thoiLuong, lastSessionTimeUtc, nowUtc))
        {
            lyDoKhongCongDiem = "PHAT_HIEN_SPAM";
            message = "Đã lưu lịch sử tu tập. Hệ thống phát hiện thao tác bất thường nên không cộng điểm công đức cho phiên này";
        }
        else
        {
            var soLuotHomNay = await db.LichsuCongducs
                .AsNoTracking()
                .CountAsync(
                    x => x.MaNguoiDung == maNguoiDung
                        && x.MaQuyTac == quyTac.MaQuyTac
                        && x.ThoiGianTichDiem == today,
                    cancellationToken);

            if (soLuotHomNay >= quyTac.GioiHanLuotNgay)
            {
                lyDoKhongCongDiem = "DAT_GIOI_HAN_NGAY";
                message = "Đã lưu lịch sử tu tập. Bạn đã đạt giới hạn lượt tích điểm công đức trong ngày";
            }
            else
            {
                duocCongDiem = true;
                diemNhanDuoc = quyTac.MucDiemThuong;
                nguoiDung.TongDiemCongDuc += diemNhanDuoc;

                db.LichsuCongducs.Add(new LichsuCongduc
                {
                    MaNguoiDung = maNguoiDung,
                    MaQuyTac = quyTac.MaQuyTac,
                    DiemCongDuc = diemNhanDuoc,
                    GhiChu = $"Thực hành {normalizedLoaiHinh} ({soLan} lần)",
                    ThoiGianTichDiem = today
                });

                message = $"Lưu lịch sử tu tập thành công. Bạn nhận được {diemNhanDuoc} điểm công đức.";
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        DangThucHanhResponseDto presenceSnapshot;
        lock (PresenceLock)
        {
            LastSavedTimes[(maNguoiDung, normalizedLoaiHinh)] = nowUtc;
            CleanupExpiredSessionsLocked(DateTime.UtcNow);
            ActiveSessions.Remove(maNguoiDung);
            presenceSnapshot = BuildSnapshotLocked(null);
        }

        return TuTapServiceResult<LuuLichSuTuTapResponseDto>.Created(new LuuLichSuTuTapResponseDto
        {
            Message = message,
            LichSuTuTap = new LichSuTuTapItemDto
            {
                MaLichSuTuTap = lichSuTuTap.MaTuTap, // <-- Đổi tên khóa chính nếu Entities/LichsuTutap.cs khác
                MaNguoiDung = lichSuTuTap.MaNguoiDung,
                LoaiHinh = lichSuTuTap.LoaiHinh,
                SoLanGoHoacTrangHat = lichSuTuTap.SoLanGoHoacTrangHat,
                ThoiLuongPhien = lichSuTuTap.ThoiLuongPhien,
                ThoiGianThucHien = lichSuTuTap.ThoiGianThucHien
            },
            DuocCongDiem = duocCongDiem,
            DiemCongDucNhanDuoc = diemNhanDuoc,
            TongDiemCongDucMoi = nguoiDung.TongDiemCongDuc,
            LyDoKhongCongDiem = lyDoKhongCongDiem,
            SoNguoiDangThucHanh = presenceSnapshot
        });
    }

    private static bool IsValidLoaiHinh(string value) =>
        AllLoaiHinh.Contains(value, StringComparer.Ordinal);

    private bool IsSpamSession(int soLan, int? thoiLuongPhien, DateTime? lastSessionTimeUtc, DateTime nowUtc)
    {
        if (thoiLuongPhien.HasValue)
        {
            if (thoiLuongPhien.Value == 0 && soLan > _maxTapsWithoutDuration)
            {
                return true;
            }

            if (thoiLuongPhien.Value > 0 && (double)soLan / thoiLuongPhien.Value > _maxTapsPerSecond)
            {
                return true;
            }
        }

        if (lastSessionTimeUtc.HasValue && _minSessionIntervalSeconds > 0 &&
            (nowUtc - lastSessionTimeUtc.Value).TotalSeconds < _minSessionIntervalSeconds)
        {
            return true;
        }

        return false;
    }

    private void CleanupExpiredSessionsLocked(DateTime nowUtc)
    {
        List<int>? expired = null;
        foreach (var (userId, session) in ActiveSessions)
        {
            if (nowUtc - session.LastUpdatedUtc > _presenceTimeout)
            {
                expired ??= [];
                expired.Add(userId);
            }
        }

        if (expired is null)
        {
            return;
        }

        foreach (var userId in expired)
        {
            ActiveSessions.Remove(userId);
        }
    }

    private static DangThucHanhResponseDto BuildSnapshotLocked(string? filterLoaiHinh)
    {
        var countGoMo = 0;
        var countDemTrangHat = 0;

        foreach (var session in ActiveSessions.Values)
        {
            if (session.LoaiHinh == LoaiGoMo)
            {
                countGoMo++;
            }
            else if (session.LoaiHinh == LoaiDemTrangHat)
            {
                countDemTrangHat++;
            }
        }

        if (filterLoaiHinh == LoaiGoMo)
        {
            return new DangThucHanhResponseDto
            {
                TongDangThucHanh = countGoMo,
                ChiTiet = new Dictionary<string, int> { [LoaiGoMo] = countGoMo },
                ThoiDiemCapNhat = DateTime.UtcNow
            };
        }

        if (filterLoaiHinh == LoaiDemTrangHat)
        {
            return new DangThucHanhResponseDto
            {
                TongDangThucHanh = countDemTrangHat,
                ChiTiet = new Dictionary<string, int> { [LoaiDemTrangHat] = countDemTrangHat },
                ThoiDiemCapNhat = DateTime.UtcNow
            };
        }

        return new DangThucHanhResponseDto
        {
            TongDangThucHanh = countGoMo + countDemTrangHat,
            ChiTiet = new Dictionary<string, int>
            {
                [LoaiGoMo] = countGoMo,
                [LoaiDemTrangHat] = countDemTrangHat
            },
            ThoiDiemCapNhat = DateTime.UtcNow
        };
    }

    private static TimeZoneInfo ResolveVietnamTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
        }
    }

    private static DateOnly GetVietnamToday() =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, VietnamZone));

    private sealed record ActivePracticeSession(string LoaiHinh, DateTime LastUpdatedUtc);
}