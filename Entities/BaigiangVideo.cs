using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class BaigiangVideo
{
    public int MaNoiDung { get; set; }

    public int MaNguoiDang { get; set; }

    public string TieuDe { get; set; } = null!;

    public string? TenGiangSu { get; set; }

    public string LoaiNoiDung { get; set; } = null!;

    public int? ThoiLuong { get; set; }

    public string? HinhAnh { get; set; }

    public string? DuongDanTep { get; set; }

    public string? NoiDungVanBan { get; set; }

    public int LuotXem { get; set; }

    public bool TrangThai { get; set; }

    public virtual ICollection<Lichsuxem> Lichsuxems { get; set; } = new List<Lichsuxem>();

    public virtual NguoiDung MaNguoiDangNavigation { get; set; } = null!;
}
