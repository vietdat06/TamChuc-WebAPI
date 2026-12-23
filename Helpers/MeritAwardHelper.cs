using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.Entities;

namespace TChuc.Helpers;

public sealed record MeritAwardResult(
    bool DuocCongDiem,
    int DiemCongDucNhanDuoc,
    int TongDiemCongDucMoi,
    string? LyDoKhongCongDiem);

public static class MeritAwardHelper
{
    public static async Task<MeritAwardResult> TryAwardAsync(
        TamChucDbContext db,
        NguoiDung nguoiDung,
        string maHoatDong,
        string ghiChu,
        DateOnly today,
        CancellationToken cancellationToken)
    {
        var quyTac = await db.QuytacCongducs
            .AsNoTracking()
            .FirstOrDefaultAsync(q => q.MaHoatDong == maHoatDong, cancellationToken);

        if (quyTac is null || !quyTac.TrangThai)
        {
            return new MeritAwardResult(false, 0, nguoiDung.TongDiemCongDuc, "QUY_TAC_NGUNG_HOAT_DONG");
        }

        var soLuotHomNay = await db.LichsuCongducs
            .AsNoTracking()
            .CountAsync(
                x => x.MaNguoiDung == nguoiDung.MaNguoiDung
                    && x.MaQuyTac == quyTac.MaQuyTac
                    && x.ThoiGianTichDiem == today,
                cancellationToken);

        if (soLuotHomNay >= quyTac.GioiHanLuotNgay)
        {
            return new MeritAwardResult(false, 0, nguoiDung.TongDiemCongDuc, "DAT_GIOI_HAN_NGAY");
        }

        var diem = quyTac.MucDiemThuong;
        nguoiDung.TongDiemCongDuc += diem;

        db.LichsuCongducs.Add(new LichsuCongduc
        {
            MaNguoiDung = nguoiDung.MaNguoiDung,
            MaQuyTac = quyTac.MaQuyTac,
            DiemCongDuc = diem,
            GhiChu = ghiChu.Length > 255 ? ghiChu[..255] : ghiChu,
            ThoiGianTichDiem = today
        });

        return new MeritAwardResult(true, diem, nguoiDung.TongDiemCongDuc, null);
    }
}
