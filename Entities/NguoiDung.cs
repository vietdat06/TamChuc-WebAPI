using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class NguoiDung
{
    public int MaNguoiDung { get; set; }

    public string HoTen { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string MatKhau { get; set; } = null!;

    public string? SoDienThoai { get; set; }

    public string VaiTro { get; set; } = "User";

    public int TongDiemCongDuc { get; set; }

    public bool TrangThai { get; set; }

    public DateOnly NgayTao { get; set; }

    public virtual ICollection<BaigiangVideo> BaigiangVideos { get; set; } = new List<BaigiangVideo>();

    public virtual ICollection<LichsuCongduc> LichsuCongducs { get; set; } = new List<LichsuCongduc>();

    public virtual ICollection<LichsuDanghuong> LichsuDanghuongs { get; set; } = new List<LichsuDanghuong>();

    public virtual ICollection<LichsuRutque> LichsuRutques { get; set; } = new List<LichsuRutque>();

    public virtual ICollection<LichsuTutap> LichsuTutaps { get; set; } = new List<LichsuTutap>();

    public virtual ICollection<Lichsuxem> Lichsuxems { get; set; } = new List<Lichsuxem>();

    public virtual ICollection<Thongtinchua> Thongtinchuas { get; set; } = new List<Thongtinchua>();
}
