using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class LichsuCongduc
{
    public int MaLichSu { get; set; }

    public int MaNguoiDung { get; set; }

    public int MaQuyTac { get; set; }

    public int DiemCongDuc { get; set; }

    public string GhiChu { get; set; } = null!;

    public DateOnly ThoiGianTichDiem { get; set; }

    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;

    public virtual QuytacCongduc MaQuyTacNavigation { get; set; } = null!;
}
