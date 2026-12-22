using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;

namespace TChuc.Services
{
    public interface IThongTinChuaService
    {
        Task<List<ThongTinChuaDTO>> GetListAsync(string? keyword, string? danhMuc, bool isAdmin = false);
        Task<ThongTinChuaDTO?> GetByIdAsync(int maThongTin, bool isAdmin = false);
        Task<(bool Success, string Message, ThongTinChuaDTO? Data)> CreateAsync(ThongTinChuaCreateUpdateDTO dto, int maNguoiTao);
        Task<(bool Success, int StatusCode, string Message, ThongTinChuaDTO? Data)> UpdateAsync(int maThongTin, ThongTinChuaCreateUpdateDTO dto);
        Task<(bool Success, int StatusCode, string Message)> DeleteAsync(int maThongTin);
    }

    public class ThongTinChuaService : IThongTinChuaService
    {
        private readonly TamChucDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly string[] _allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
        private const long MaxFileSize = 5 * 1024 * 1024; // 5MB

        public ThongTinChuaService(TamChucDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        public async Task<List<ThongTinChuaDTO>> GetListAsync(string? keyword, string? danhMuc, bool isAdmin = false)
        {
            var query = _context.Thongtinchuas.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                var kw = keyword.Trim().ToLower();
                query = query.Where(x => x.TieuDe.ToLower().Contains(kw) || x.NoiDung.ToLower().Contains(kw));
            }

            if (!string.IsNullOrWhiteSpace(danhMuc))
            {
                var dm = danhMuc.Trim().ToLower();
                query = query.Where(x => x.DanhMuc.ToLower() == dm);
            }

            return await query
                .OrderByDescending(x => x.NgayCapNhat)
                .Select(x => new ThongTinChuaDTO
                {
                    maThongTin = x.MaThongTin,
                    maNguoiTao = isAdmin ? x.MaNguoiTao : null,
                    tieuDe = x.TieuDe,
                    danhMuc = x.DanhMuc,
                    noiDung = x.NoiDung,
                    hinhAnh = x.HinhAnh,
                    ngayCapNhat = x.NgayCapNhat
                }).ToListAsync();
        }

        public async Task<ThongTinChuaDTO?> GetByIdAsync(int maThongTin, bool isAdmin = false)
        {
            var item = await _context.Thongtinchuas.FindAsync(maThongTin);
            if (item == null) return null;

            return new ThongTinChuaDTO
            {
                maThongTin = item.MaThongTin,
                maNguoiTao = isAdmin ? item.MaNguoiTao : null,
                tieuDe = item.TieuDe,
                danhMuc = item.DanhMuc,
                noiDung = item.NoiDung,
                hinhAnh = item.HinhAnh,
                ngayCapNhat = item.NgayCapNhat
            };
        }

        private async Task<(bool Ok, string? PathOrError)> SaveImageAsync(IFormFile? file, string? imageUrl)
        {
            if (file != null && file.Length > 0)
            {
                var ext = Path.GetExtension(file.FileName).ToLower();
                if (!_allowedExtensions.Contains(ext) || file.Length > MaxFileSize)
                    return (false, "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp hình ảnh");

                var uploadsFolder = Path.Combine(_env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"), "images", "thong-tin-chua");
                Directory.CreateDirectory(uploadsFolder);

                var fileName = $"{Guid.NewGuid()}{ext}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                return (true, $"/images/thong-tin-chua/{fileName}");
            }

            return (true, imageUrl);
        }

        public async Task<(bool Success, string Message, ThongTinChuaDTO? Data)> CreateAsync(ThongTinChuaCreateUpdateDTO dto, int maNguoiTao)
        {
            bool isDuplicate = await _context.Thongtinchuas.AnyAsync(x =>
                x.DanhMuc.ToLower() == dto.danhMuc.Trim().ToLower() &&
                x.TieuDe.ToLower() == dto.tieuDe.Trim().ToLower());

            if (isDuplicate)
                return (false, "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp hình ảnh", null);

            var imgResult = await SaveImageAsync(dto.fileHinhAnh, dto.hinhAnh);
            if (!imgResult.Ok)
                return (false, imgResult.PathOrError!, null);

            var entity = new Thongtinchua
            {
                MaNguoiTao = maNguoiTao,
                TieuDe = dto.tieuDe.Trim(),
                DanhMuc = dto.danhMuc.Trim(),
                NoiDung = dto.noiDung.Trim(),
                HinhAnh = imgResult.PathOrError,
                NgayCapNhat = DateOnly.FromDateTime(DateTime.Now)
            };

            _context.Thongtinchuas.Add(entity);
            await _context.SaveChangesAsync();

            var resultDto = new ThongTinChuaDTO
            {
                maThongTin = entity.MaThongTin,
                maNguoiTao = entity.MaNguoiTao,
                tieuDe = entity.TieuDe,
                danhMuc = entity.DanhMuc,
                noiDung = entity.NoiDung,
                hinhAnh = entity.HinhAnh,
                ngayCapNhat = entity.NgayCapNhat
            };

            return (true, "Thêm thông tin chùa Tam Chúc thành công", resultDto);
        }

        public async Task<(bool Success, int StatusCode, string Message, ThongTinChuaDTO? Data)> UpdateAsync(int maThongTin, ThongTinChuaCreateUpdateDTO dto)
        {
            var entity = await _context.Thongtinchuas.FindAsync(maThongTin);
            if (entity == null)
                return (false, 404, "Không tìm thấy thông tin chùa Tam Chúc", null);

            bool isDuplicate = await _context.Thongtinchuas.AnyAsync(x =>
                x.MaThongTin != maThongTin &&
                x.DanhMuc.ToLower() == dto.danhMuc.Trim().ToLower() &&
                x.TieuDe.ToLower() == dto.tieuDe.Trim().ToLower());

            if (isDuplicate)
                return (false, 400, "Vui lòng nhập đầy đủ thông tin bắt buộc và kiểm tra lại định dạng dữ liệu, tệp hình ảnh", null);

            var imgResult = await SaveImageAsync(dto.fileHinhAnh, dto.hinhAnh);
            if (!imgResult.Ok)
                return (false, 400, imgResult.PathOrError!, null);

            entity.TieuDe = dto.tieuDe.Trim();
            entity.DanhMuc = dto.danhMuc.Trim();
            entity.NoiDung = dto.noiDung.Trim();
            if (!string.IsNullOrEmpty(imgResult.PathOrError))
            {
                entity.HinhAnh = imgResult.PathOrError;
            }
            entity.NgayCapNhat = DateOnly.FromDateTime(DateTime.Now);

            await _context.SaveChangesAsync();

            var resultDto = new ThongTinChuaDTO
            {
                maThongTin = entity.MaThongTin,
                maNguoiTao = entity.MaNguoiTao,
                tieuDe = entity.TieuDe,
                danhMuc = entity.DanhMuc,
                noiDung = entity.NoiDung,
                hinhAnh = entity.HinhAnh,
                ngayCapNhat = entity.NgayCapNhat
            };

            return (true, 200, "Cập nhật thông tin chùa Tam Chúc thành công", resultDto);
        }

        public async Task<(bool Success, int StatusCode, string Message)> DeleteAsync(int maThongTin)
        {
            var entity = await _context.Thongtinchuas.FindAsync(maThongTin);
            if (entity == null)
                return (false, 404, "Không tìm thấy thông tin chùa Tam Chúc");

            _context.Thongtinchuas.Remove(entity);
            await _context.SaveChangesAsync();
            return (true, 200, "Xóa thông tin chùa Tam Chúc thành công");
        }
    }
}