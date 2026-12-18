using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using TChuc.Data;
using TChuc.DTOs;
using TChuc.Entities;

namespace TChuc.Services
{
    public interface IQueService
    {
        // UC-04: Rút quẻ
        Task<KetQuaRutQueDTO?> RutQueAsync(RutQueRequestDTO request);
        Task<List<LichSuRutQueDTO>> LayLichSuRutQueAsync(int maNguoiDung);

        // UC-09: Quản lý dữ liệu quẻ
        Task<List<QueResponseDTO>> LayDanhSachQueAsync(string? keyword, string? loaiQue, bool? trangThai);
        Task<(bool Success, string Message, QueResponseDTO? Data)> ThemQueAsync(QueCreateUpdateDTO dto);
        Task<(bool Success, int StatusCode, string Message, QueResponseDTO? Data)> SuaQueAsync(int maQue, QueCreateUpdateDTO dto);
        Task<(bool Success, int StatusCode, string Message)> XoaQueAsync(int maQue);
    }

    public class QueService : IQueService
    {
        private readonly TamChucDbContext _context;

        public QueService(TamChucDbContext context)
        {
            _context = context;
        }

        // --- UC-04: Rút quẻ ngẫu nhiên ---
        public async Task<KetQuaRutQueDTO?> RutQueAsync(RutQueRequestDTO request)
        {
            var danhSachQue = await _context.Ques
                .Where(q => q.TrangThai == true)
                .ToListAsync();

            if (!danhSachQue.Any())
                return null;

            var random = new Random();
            var queChon = danhSachQue[random.Next(danhSachQue.Count)];

            var lichSu = new LichsuRutque
            {
                MaNguoiDung = request.MaNguoiDung,
                MaQue = queChon.MaQue,
                LoiCauNguyen = request.LoiCauNguyen,
                ThoiGianRut = DateOnly.FromDateTime(DateTime.Now)
            };

            _context.LichsuRutques.Add(lichSu);
            await _context.SaveChangesAsync();

            // TODO: Sau này ghép với CongDucService để kiểm tra QUYTAC_CONGDUC và cộng điểm thực tế
            int diemCongDuc = 10;

            return new KetQuaRutQueDTO
            {
                MaQue = queChon.MaQue,
                SoQue = queChon.SoQue,
                TenQue = queChon.TenQue,
                LoaiQue = queChon.LoaiQue,
                NoiDung = queChon.NoiDung,
                LoiGiaiNghia = queChon.LoiGiaiNghia,
                ThoiGianRut = lichSu .ThoiGianRut,
                DiemCongDucNhanDuoc = diemCongDuc
            };
        }

        // --- UC-04: Lấy lịch sử rút quẻ ---
        public async Task<List<LichSuRutQueDTO>> LayLichSuRutQueAsync(int maNguoiDung)
        {
            return await _context.LichsuRutques
                .Where(ls => ls.MaNguoiDung == maNguoiDung)
                .Join(_context.Ques,
                      ls => ls.MaQue,
                      q => q.MaQue,
                      (ls, q) => new LichSuRutQueDTO
                      {
                          MaRutQue = ls.MaRutQue,
                          SoQue = q.SoQue,
                          TenQue = q.TenQue,
                          LoaiQue = q.LoaiQue,
                          NoiDung = q.NoiDung,
                          LoiGiaiNghia = q.LoiGiaiNghia,
                          LoiCauNguyen = ls.LoiCauNguyen,
                          ThoiGianRut = ls.ThoiGianRut
                      })
                .OrderByDescending(x => x.ThoiGianRut)
                .ToListAsync();
        }

        // --- UC-09: Lấy danh sách & Tìm kiếm quẻ ---
        public async Task<List<QueResponseDTO>> LayDanhSachQueAsync(string? keyword, string? loaiQue, bool? trangThai)
        {
            var query = _context.Ques.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                query = query.Where(q =>
                    q.SoQue.ToString().Contains(kw) ||
                    q.TenQue.ToLower().Contains(kw) ||
                    q.NoiDung.ToLower().Contains(kw) ||
                    q.LoiGiaiNghia.ToLower().Contains(kw));
            }

            if (!string.IsNullOrWhiteSpace(loaiQue))
            {
                string lq = loaiQue.Trim().ToLower();
                query = query.Where(q => q.LoaiQue.ToLower() == lq);
            }

            if (trangThai.HasValue)
            {
                query = query.Where(q => q.TrangThai == trangThai.Value);
            }

            return await query.Select(q => new QueResponseDTO
            {
                MaQue = q.MaQue,
                SoQue = q.SoQue,
                TenQue = q.TenQue,
                LoaiQue = q.LoaiQue,
                NoiDung = q.NoiDung,
                LoiGiaiNghia = q.LoiGiaiNghia,
                TrangThai = q.TrangThai
            }).ToListAsync();
        }

        // --- UC-09: Thêm mới quẻ ---
        public async Task<(bool Success, string Message, QueResponseDTO? Data)> ThemQueAsync(QueCreateUpdateDTO dto)
        {
            bool exists = await _context.Ques.AnyAsync(q =>
                q.SoQue == dto.SoQue || q.TenQue.ToLower() == dto.TenQue.Trim().ToLower());

            if (exists)
                return (false, "Số quẻ hoặc tên quẻ đã tồn tại trong hệ thống.", null);

            var entity = new Que
            {
                SoQue = dto.SoQue,
                TenQue = dto.TenQue.Trim(),
                LoaiQue = dto.LoaiQue.Trim(),
                NoiDung = dto.NoiDung.Trim(),
                LoiGiaiNghia = dto.LoiGiaiNghia.Trim(),
                TrangThai = dto.TrangThai
            };

            _context.Ques.Add(entity);
            await _context.SaveChangesAsync();

            return (true, "Thêm quẻ thành công.", new QueResponseDTO
            {
                MaQue = entity.MaQue,
                SoQue = entity.SoQue,
                TenQue = entity.TenQue,
                LoaiQue = entity.LoaiQue,
                NoiDung = entity.NoiDung,
                LoiGiaiNghia = entity.LoiGiaiNghia,
                TrangThai = entity.TrangThai
            });
        }

        // --- UC-09: Cập nhật thông tin quẻ ---
        public async Task<(bool Success, int StatusCode, string Message, QueResponseDTO? Data)> SuaQueAsync(int maQue, QueCreateUpdateDTO dto)
        {
            var entity = await _context.Ques.FindAsync(maQue);
            if (entity == null)
                return (false, 404, "Không tìm thấy quẻ.", null);

            bool duplicate = await _context.Ques.AnyAsync(q =>
                q.MaQue != maQue &&
                (q.SoQue == dto.SoQue || q.TenQue.ToLower() == dto.TenQue.Trim().ToLower()));

            if (duplicate)
                return (false, 409, "Số quẻ hoặc tên quẻ bị trùng với quẻ khác.", null);

            entity.SoQue = dto.SoQue;
            entity.TenQue = dto.TenQue.Trim();
            entity.LoaiQue = dto.LoaiQue.Trim();
            entity.NoiDung = dto.NoiDung.Trim();
            entity.LoiGiaiNghia = dto.LoiGiaiNghia.Trim();
            entity.TrangThai = dto.TrangThai;

            await _context.SaveChangesAsync();

            return (true, 200, "Cập nhật quẻ thành công.", new QueResponseDTO
            {
                MaQue = entity.MaQue,
                SoQue = entity.SoQue,
                TenQue = entity.TenQue,
                LoaiQue = entity.LoaiQue,
                NoiDung = entity.NoiDung,
                LoiGiaiNghia = entity.LoiGiaiNghia,
                TrangThai = entity.TrangThai
            });
        }

        // --- UC-09: Xóa dữ liệu quẻ ---
        public async Task<(bool Success, int StatusCode, string Message)> XoaQueAsync(int maQue)
        {
            var entity = await _context.Ques.FindAsync(maQue);
            if (entity == null)
                return (false, 404, "Không tìm thấy quẻ.");

            bool daCoLichSu = await _context.LichsuRutques.AnyAsync(ls => ls.MaQue == maQue);
            if (daCoLichSu)
                return (false, 409, "Không thể xóa quẻ đã có dữ liệu lịch sử rút quẻ. Vui lòng chuyển sang trạng thái ẩn.");

            _context.Ques.Remove(entity);
            await _context.SaveChangesAsync();

            return (true, 200, "Xóa quẻ thành công.");
        }
    }
}