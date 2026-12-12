using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class Que
{
    public int MaQue { get; set; }

    public int SoQue { get; set; }

    public string TenQue { get; set; } = null!;

    public string LoaiQue { get; set; } = null!;

    public string NoiDung { get; set; } = null!;

    public string LoiGiaiNghia { get; set; } = null!;

    public bool TrangThai { get; set; }

    public virtual ICollection<LichsuRutque> LichsuRutques { get; set; } = new List<LichsuRutque>();
}
