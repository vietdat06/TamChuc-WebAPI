using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class Thongtinchua
{
    public int MaThongTin { get; set; }

    public int MaNguoiTao { get; set; }

    public string TieuDe { get; set; } = null!;

    public string DanhMuc { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    public string? HinhAnh { get; set; }

    public DateOnly NgayCapNhat { get; set; }

    public bool TrangThai { get; set; }

    public virtual NguoiDung MaNguoiTaoNavigation { get; set; } = null!;
}
