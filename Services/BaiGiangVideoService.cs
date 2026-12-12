using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;

namespace TChuc.Services
{
    public class BaiGiangVideoService : IBaiGiangVideoService
    {
        private readonly TamChucDbContext _context;

        public BaiGiangVideoService(TamChucDbContext context)
        {
            _context = context;
        }

        // API 1: Lấy danh sách và tìm kiếm bài giảng / video Phật pháp
        public async Task<List<BaiGiangVideoItemDto>> GetDanhSachAsync(string? keyword, string? loaiNoiDung)
        {
            var query = _context.BaigiangVideos
                .Where(x => x.TrangThai == true)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim();
                query = query.Where(x => x.TieuDe.Contains(kw) ||
                                        (x.TenGiangSu != null && x.TenGiangSu.Contains(kw)));
            }

            if (!string.IsNullOrWhiteSpace(loaiNoiDung))
            {
                var loai = loaiNoiDung.Trim().ToUpper();
                query = query.Where(x => x.LoaiNoiDung.ToUpper() == loai);
            }

            return await query
                .OrderByDescending(x => x.MaNoiDung)
                .Select(x => new BaiGiangVideoItemDto
                {
                    MaNoiDung = x.MaNoiDung,
                    TieuDe = x.TieuDe,
                    TenGiangSu = x.TenGiangSu,
                    LoaiNoiDung = x.LoaiNoiDung,
                    ThoiLuong = x.ThoiLuong,
                    HinhAnh = x.HinhAnh,
                    LuotXem = x.LuotXem
                })
                .ToListAsync();
        }

        // API 2: Lấy thông tin chi tiết bài giảng / video và cập nhật lượt xem
        public async Task<(int StatusCode, string Message, BaiGiangVideoDetailDto? Data)> GetChiTietAsync(int maNoiDung)
        {
            var baiGiang = await _context.BaigiangVideos
                .FirstOrDefaultAsync(x => x.MaNoiDung == maNoiDung);

            if (baiGiang == null || !baiGiang.TrangThai)
            {
                return (404, "Bài giảng hoặc video không còn khả dụng", null);
            }

            if (string.IsNullOrWhiteSpace(baiGiang.DuongDanTep))
            {
                return (422, "Không thể phát nội dung vào thời điểm này, vui lòng thử lại sau", null);
            }

            baiGiang.LuotXem += 1;
            await _context.SaveChangesAsync();

            var detail = new BaiGiangVideoDetailDto
            {
                MaNoiDung = baiGiang.MaNoiDung,
                MaNguoiDang = baiGiang.MaNguoiDang,
                TieuDe = baiGiang.TieuDe,
                TenGiangSu = baiGiang.TenGiangSu,
                LoaiNoiDung = baiGiang.LoaiNoiDung,
                ThoiLuong = baiGiang.ThoiLuong,
                HinhAnh = baiGiang.HinhAnh,
                DuongDanTep = baiGiang.DuongDanTep,
                NoiDungVanBan = baiGiang.NoiDungVanBan,
                LuotXem = baiGiang.LuotXem,
                TrangThai = baiGiang.TrangThai
            };

            return (200, "Lấy thông tin chi tiết bài giảng/video thành công", detail);
        }

        // API 3: Ghi nhận lịch sử nghe bài giảng / xem video
        public async Task<(int StatusCode, string Message, LichSuXemResponseDto? Data)> LuuLichSuXemAsync(CreateLichSuXemRequest request)
        {
            if (!request.MaNoiDung.HasValue || request.MaNoiDung.Value <= 0)
            {
                return (400, "Thiếu maNoiDung hoặc mã nội dung không hợp lệ", null);
            }

            if (string.IsNullOrWhiteSpace(request.ThoiGianXem) || !TimeOnly.TryParse(request.ThoiGianXem, out var thoiGian))
            {
                return (400, "Sai định dạng thoiGianXem (định dạng chuẩn: HH:mm:ss)", null);
            }

            var noiDungTonTai = await _context.BaigiangVideos
                .AnyAsync(x => x.MaNoiDung == request.MaNoiDung.Value && x.TrangThai);

            if (!noiDungTonTai)
            {
                return (404, "Không tìm thấy maNoiDung tương ứng trong CSDL", null);
            }

            if (request.MaNguoiDung.HasValue)
            {
                var nguoiDungTonTai = await _context.NguoiDungs
                    .AnyAsync(x => x.MaNguoiDung == request.MaNguoiDung.Value);

                if (!nguoiDungTonTai)
                {
                    return (404, "Không tìm thấy maNguoiDung tương ứng trong CSDL", null);
                }
            }

            var entity = new Lichsuxem
            {
                MaNguoiDung = request.MaNguoiDung,
                MaNoiDung = request.MaNoiDung.Value,
                ThoiGianXem = thoiGian
            };

            _context.Lichsuxems.Add(entity);
            await _context.SaveChangesAsync();

            var response = new LichSuXemResponseDto
            {
                MaLichSuXem = entity.MaLichSuXem,
                MaNguoiDung = entity.MaNguoiDung,
                MaNoiDung = entity.MaNoiDung,
                ThoiGianXem = entity.ThoiGianXem.ToString("HH:mm:ss")
            };

            return (201, "Ghi nhận lịch sử xem thành công", response);
        }
    }
}