using System;
using System.Collections.Generic;

namespace TChuc.Entities;

public partial class LichsuDanghuong
{
    public int MaDangHuong { get; set; }

    public int MaNguoiDung { get; set; }

    public string KhuVucTho { get; set; } = null!;

    public string LoaiHuong { get; set; } = null!;

    public string? LoiKhanNguyen { get; set; }

    public DateOnly ThoiGianDang { get; set; }

    public virtual NguoiDung MaNguoiDungNavigation { get; set; } = null!;
}
