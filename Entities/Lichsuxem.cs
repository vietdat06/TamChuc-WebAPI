using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class Lichsuxem
{
    public int MaLichSuXem { get; set; }

    public int? MaNguoiDung { get; set; }

    public int MaNoiDung { get; set; }

    public TimeOnly ThoiGianXem { get; set; }

    public virtual NguoiDung? MaNguoiDungNavigation { get; set; }

    public virtual BaigiangVideo MaNoiDungNavigation { get; set; } = null!;
}
