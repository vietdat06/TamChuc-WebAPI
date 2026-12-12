using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class LichsuRutque
{
    public int MaRutQue { get; set; }

    public int MaNguoiDung { get; set; }

    public int MaQue { get; set; }

    public string? LoiCauNguyen { get; set; }

    public DateOnly ThoiGianRut { get; set; }

    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;

    public virtual Que MaQueNavigation { get; set; } = null!;
}
