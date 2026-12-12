using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class QuytacCongduc
{
    public int MaQuyTac { get; set; }

    public string MaHoatDong { get; set; } = null!;

    public string TenHoatDong { get; set; } = null!;

    public int MucDiemThuong { get; set; }

    public int GioiHanLuotNgay { get; set; }

    public bool TrangThai { get; set; }

    public virtual ICollection<LichsuCongduc> LichsuCongducs { get; set; } = new List<LichsuCongduc>();
}
