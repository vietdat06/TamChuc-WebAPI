using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class LichsuTutap
{
    public int MaTuTap { get; set; }

    public int MaNguoiDung { get; set; }

    public string LoaiHinh { get; set; } = null!;

    public int SoLanGoHoacTrangHat { get; set; }

    public int? ThoiLuongPhien { get; set; }

    public DateOnly ThoiGianThucHien { get; set; }

    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
}
