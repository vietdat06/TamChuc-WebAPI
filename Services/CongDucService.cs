using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;

namespace TChuc.Services
{
    public class CongDucService : ICongDucService
    {
        private readonly TamChucDbContext _context;

        public CongDucService(TamChucDbContext context)
        {
            _context = context;
        }

        // API 4: Lấy danh sách và tìm kiếm lịch sử tích điểm công đức của người dùng
        public async Task<(int StatusCode, string Message, List<LichSuCongDucItemDto>? Data)> GetLichSuCongDucAsync(
            string? keyword, DateOnly? tuNgay, DateOnly? denNgay)
        {
            if (tuNgay.HasValue && denNgay.HasValue && tuNgay.Value > denNgay.Value)
            {
                return (400, "Khoảng thời gian lọc không hợp lệ (tuNgay phải nhỏ hơn hoặc bằng denNgay)", null);
            }

            var query = _context.LichsuCongducs
                .Include(x => x.MaNguoiDungNavigation)
                .Include(x => x.MaQuyTacNavigation)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                query = query.Where(x => x.MaNguoiDungNavigation.HoTen.Contains(kw));
            }

            if (tuNgay.HasValue)
            {
                query = query.Where(x => x.ThoiGianTichDiem >= tuNgay.Value);
            }

            if (denNgay.HasValue)
            {
                query = query.Where(x => x.ThoiGianTichDiem <= denNgay.Value);
            }

            var data = await query
                .OrderByDescending(x => x.ThoiGianTichDiem)
                .ThenByDescending(x => x.MaLichSu)
                .Select(x => new LichSuCongDucItemDto
                {
                    MaLichSu = x.MaLichSu,
                    MaNguoiDung = x.MaNguoiDung,
                    HoTen = x.MaNguoiDungNavigation.HoTen,
                    MaQuyTac = x.MaQuyTac,
                    TenHoatDong = x.MaQuyTacNavigation.TenHoatDong,
                    DiemCongDuc = x.DiemCongDuc,
                    GhiChu = x.GhiChu,
                    ThoiGianTichDiem = x.ThoiGianTichDiem
                })
                .ToListAsync();

            return (200, "Lấy lịch sử công đức thành công", data);
        }

        // API 5: Lấy danh sách cấu hình quy tắc tính điểm công đức
        public async Task<List<QuyTacCongDucDto>> GetDanhSachQuyTacAsync()
        {
            return await _context.QuytacCongducs
                .OrderBy(x => x.MaQuyTac)
                .Select(x => new QuyTacCongDucDto
                {
                    MaQuyTac = x.MaQuyTac,
                    MaHoatDong = x.MaHoatDong,
                    TenHoatDong = x.TenHoatDong,
                    MucDiemThuong = x.MucDiemThuong,
                    GioiHanLuotNgay = x.GioiHanLuotNgay,
                    TrangThai = x.TrangThai
                })
                .ToListAsync();
        }

        // API 6: Cập nhật quy tắc tính điểm công đức
        public async Task<(int StatusCode, string Message, QuyTacCongDucDto? Data)> CapNhatQuyTacAsync(
            int maQuyTac, UpdateQuyTacCongDucRequest request)
        {
            const string validationError = "Vui lòng nhập đầy đủ thông tin và giá trị điểm, số lượt phải là số nguyên không âm";

            if (string.IsNullOrWhiteSpace(request.TenHoatDong) ||
                !request.MucDiemThuong.HasValue || request.MucDiemThuong.Value < 0 ||
                !request.GioiHanLuotNgay.HasValue || request.GioiHanLuotNgay.Value < 0)
            {
                return (400, validationError, null);
            }

            var quyTac = await _context.QuytacCongducs.FindAsync(maQuyTac);
            if (quyTac == null)
            {
                return (404, $"Không tìm thấy quy tắc tính điểm với mã {maQuyTac}", null);
            }

            quyTac.TenHoatDong = request.TenHoatDong.Trim();
            quyTac.MucDiemThuong = request.MucDiemThuong.Value;
            quyTac.GioiHanLuotNgay = request.GioiHanLuotNgay.Value;
            if (request.TrangThai.HasValue)
            {
                quyTac.TrangThai = request.TrangThai.Value;
            }

            await _context.SaveChangesAsync();

            var updated = new QuyTacCongDucDto
            {
                MaQuyTac = quyTac.MaQuyTac,
                MaHoatDong = quyTac.MaHoatDong,
                TenHoatDong = quyTac.TenHoatDong,
                MucDiemThuong = quyTac.MucDiemThuong,
                GioiHanLuotNgay = quyTac.GioiHanLuotNgay,
                TrangThai = quyTac.TrangThai
            };

            return (200, "Cập nhật quy tắc tính điểm công đức thành công", updated);
        }
    }
}