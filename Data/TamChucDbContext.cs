using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using TChuc.Entities;

namespace TChuc.Data;

public partial class TamChucDbContext : DbContext
{
    public TamChucDbContext()
    {
    }

    public TamChucDbContext(DbContextOptions<TamChucDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<BaigiangVideo> BaigiangVideos { get; set; }

    public virtual DbSet<LichsuCongduc> LichsuCongducs { get; set; }

    public virtual DbSet<LichsuDanghuong> LichsuDanghuongs { get; set; }

    public virtual DbSet<LichsuRutque> LichsuRutques { get; set; }

    public virtual DbSet<LichsuTutap> LichsuTutaps { get; set; }

    public virtual DbSet<Lichsuxem> Lichsuxems { get; set; }

    public virtual DbSet<NguoiDung> NguoiDungs { get; set; }

    public virtual DbSet<Que> Ques { get; set; }

    public virtual DbSet<QuytacCongduc> QuytacCongducs { get; set; }

    public virtual DbSet<Thongtinchua> Thongtinchuas { get; set; }

    // protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
      //  => optionsBuilder.UseSqlServer("Server=BEDAT;Database=TamChucDB;Trusted_Connection=True;TrustServerCertificate=True;");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BaigiangVideo>(entity =>
        {
            entity.HasKey(e => e.MaNoiDung).HasName("PK__BAIGIANG__621758CBC911802A");

            entity.ToTable("BAIGIANG_VIDEO");

            entity.Property(e => e.MaNoiDung).HasColumnName("maNoiDung");
            entity.Property(e => e.DuongDanTep)
                .HasMaxLength(255)
                .HasColumnName("duongDanTep");
            entity.Property(e => e.HinhAnh)
                .HasMaxLength(255)
                .HasColumnName("hinhAnh");
            entity.Property(e => e.LoaiNoiDung)
                .HasMaxLength(255)
                .HasColumnName("loaiNoiDung");
            entity.Property(e => e.LuotXem).HasColumnName("luotXem");
            entity.Property(e => e.MaNguoiDang).HasColumnName("maNguoiDang");
            entity.Property(e => e.NoiDungVanBan).HasColumnName("noiDungVanBan");
            entity.Property(e => e.TenGiangSu)
                .HasMaxLength(255)
                .HasColumnName("tenGiangSu");
            entity.Property(e => e.ThoiLuong).HasColumnName("thoiLuong");
            entity.Property(e => e.TieuDe)
                .HasMaxLength(255)
                .HasColumnName("tieuDe");
            entity.Property(e => e.TrangThai)
                .HasDefaultValue(true)
                .HasColumnName("trangThai");

            entity.HasOne(d => d.MaNguoiDangNavigation).WithMany(p => p.BaigiangVideos)
                .HasForeignKey(d => d.MaNguoiDang)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BaiGiang_NguoiDung");
        });

        modelBuilder.Entity<LichsuCongduc>(entity =>
        {
            entity.HasKey(e => e.MaLichSu).HasName("PK__LICHSU_C__1F9C95FDB481BCDE");

            entity.ToTable("LICHSU_CONGDUC");

            entity.Property(e => e.MaLichSu).HasColumnName("maLichSu");
            entity.Property(e => e.DiemCongDuc).HasColumnName("diemCongDuc");
            entity.Property(e => e.GhiChu)
                .HasMaxLength(255)
                .HasColumnName("ghiChu");
            entity.Property(e => e.MaNguoiDung).HasColumnName("maNguoiDung");
            entity.Property(e => e.MaQuyTac).HasColumnName("maQuyTac");
            entity.Property(e => e.ThoiGianTichDiem)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("thoiGianTichDiem");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.LichsuCongducs)
                .HasForeignKey(d => d.MaNguoiDung)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuCongDuc_NguoiDung");

            entity.HasOne(d => d.MaQuyTacNavigation).WithMany(p => p.LichsuCongducs)
                .HasForeignKey(d => d.MaQuyTac)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuCongDuc_QuyTac");
        });

        modelBuilder.Entity<LichsuDanghuong>(entity =>
        {
            entity.HasKey(e => e.MaDangHuong).HasName("PK__LICHSU_D__15A2E9AFA7CFA46B");

            entity.ToTable("LICHSU_DANGHUONG");

            entity.Property(e => e.MaDangHuong).HasColumnName("maDangHuong");
            entity.Property(e => e.KhuVucTho)
                .HasMaxLength(255)
                .HasColumnName("khuVucTho");
            entity.Property(e => e.LoaiHuong)
                .HasMaxLength(255)
                .HasColumnName("loaiHuong");
            entity.Property(e => e.LoiKhanNguyen)
                .HasMaxLength(255)
                .HasColumnName("loiKhanNguyen");
            entity.Property(e => e.MaNguoiDung).HasColumnName("maNguoiDung");
            entity.Property(e => e.ThoiGianDang)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("thoiGianDang");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.LichsuDanghuongs)
                .HasForeignKey(d => d.MaNguoiDung)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuDangHuong_NguoiDung");
        });

        modelBuilder.Entity<LichsuRutque>(entity =>
        {
            entity.HasKey(e => e.MaRutQue).HasName("PK__LICHSU_R__788F9B0E58FBE418");

            entity.ToTable("LICHSU_RUTQUE");

            entity.Property(e => e.MaRutQue).HasColumnName("maRutQue");
            entity.Property(e => e.LoiCauNguyen)
                .HasMaxLength(255)
                .HasColumnName("loiCauNguyen");
            entity.Property(e => e.MaNguoiDung).HasColumnName("maNguoiDung");
            entity.Property(e => e.MaQue).HasColumnName("maQue");
            entity.Property(e => e.ThoiGianRut)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("thoiGianRut");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.LichsuRutques)
                .HasForeignKey(d => d.MaNguoiDung)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuRutQue_NguoiDung");

            entity.HasOne(d => d.MaQueNavigation).WithMany(p => p.LichsuRutques)
                .HasForeignKey(d => d.MaQue)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuRutQue_Que");
        });

        modelBuilder.Entity<LichsuTutap>(entity =>
        {
            entity.HasKey(e => e.MaTuTap).HasName("PK__LICHSU_T__E8BA4C8546D9227E");

            entity.ToTable("LICHSU_TUTAP");

            entity.Property(e => e.MaTuTap).HasColumnName("maTuTap");
            entity.Property(e => e.LoaiHinh)
                .HasMaxLength(255)
                .HasColumnName("loaiHinh");
            entity.Property(e => e.MaNguoiDung).HasColumnName("maNguoiDung");
            entity.Property(e => e.SoLanGoHoacTrangHat).HasColumnName("soLanGoHoacTrangHat");
            entity.Property(e => e.ThoiGianThucHien)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("thoiGianThucHien");
            entity.Property(e => e.ThoiLuongPhien).HasColumnName("thoiLuongPhien");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.LichsuTutaps)
                .HasForeignKey(d => d.MaNguoiDung)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuTuTap_NguoiDung");
        });

        modelBuilder.Entity<Lichsuxem>(entity =>
        {
            entity.HasKey(e => e.MaLichSuXem).HasName("PK__LICHSUXE__37CF3C7B4FDEABCC");

            entity.ToTable("LICHSUXEM");

            entity.Property(e => e.MaLichSuXem).HasColumnName("maLichSuXem");
            entity.Property(e => e.MaNguoiDung).HasColumnName("maNguoiDung");
            entity.Property(e => e.MaNoiDung).HasColumnName("maNoiDung");
            entity.Property(e => e.ThoiGianXem).HasColumnName("thoiGianXem");

            entity.HasOne(d => d.MaNguoiDungNavigation).WithMany(p => p.Lichsuxems)
                .HasForeignKey(d => d.MaNguoiDung)
                .HasConstraintName("FK_LichSuXem_NguoiDung");

            entity.HasOne(d => d.MaNoiDungNavigation).WithMany(p => p.Lichsuxems)
                .HasForeignKey(d => d.MaNoiDung)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuXem_BaiGiang");
        });

        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.HasKey(e => e.MaNguoiDung).HasName("PK__NGUOI_DU__446439EAC30BF9DC");

            entity.ToTable("NGUOI_DUNG");

            entity.HasIndex(e => e.Email, "UQ__NGUOI_DU__A9D1053484E9400A").IsUnique();

            entity.Property(e => e.MaNguoiDung).HasColumnName("maNguoiDung");
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.Property(e => e.HoTen)
                .HasMaxLength(255)
                .HasColumnName("hoTen");
            entity.Property(e => e.MatKhau)
                .HasMaxLength(255)
                .HasColumnName("matKhau");
            entity.Property(e => e.NgayTao)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("ngayTao");
            entity.Property(e => e.SoDienThoai)
                .HasMaxLength(15)
                .IsUnicode(false)
                .HasColumnName("soDienThoai");
            entity.Property(e => e.TongDiemCongDuc).HasColumnName("tongDiemCongDuc");
            entity.Property(e => e.TrangThai)
                .HasDefaultValue(true)
                .HasColumnName("trangThai");
        });

        modelBuilder.Entity<Que>(entity =>
        {
            entity.HasKey(e => e.MaQue).HasName("PK__QUE__246CBF0276A9B52E");

            entity.ToTable("QUE");

            entity.HasIndex(e => e.SoQue, "UQ__QUE__528C6BEFFA73570F").IsUnique();

            entity.HasIndex(e => e.TenQue, "UQ__QUE__AF8955B4C476D4FE").IsUnique();

            entity.Property(e => e.MaQue).HasColumnName("maQue");
            entity.Property(e => e.LoaiQue)
                .HasMaxLength(255)
                .HasColumnName("loaiQue");
            entity.Property(e => e.LoiGiaiNghia).HasColumnName("loiGiaiNghia");
            entity.Property(e => e.NoiDung).HasColumnName("noiDung");
            entity.Property(e => e.SoQue).HasColumnName("soQue");
            entity.Property(e => e.TenQue)
                .HasMaxLength(255)
                .HasColumnName("tenQue");
            entity.Property(e => e.TrangThai)
                .HasDefaultValue(true)
                .HasColumnName("trangThai");
        });

        modelBuilder.Entity<QuytacCongduc>(entity =>
        {
            entity.HasKey(e => e.MaQuyTac).HasName("PK__QUYTAC_C__F900C3B038B677BD");

            entity.ToTable("QUYTAC_CONGDUC");

            entity.HasIndex(e => e.MaHoatDong, "UQ__QUYTAC_C__8DFF327FC629CFA5").IsUnique();

            entity.Property(e => e.MaQuyTac).HasColumnName("maQuyTac");
            entity.Property(e => e.GioiHanLuotNgay)
                .HasDefaultValue(1)
                .HasColumnName("gioiHanLuotNgay");
            entity.Property(e => e.MaHoatDong)
                .HasMaxLength(255)
                .IsUnicode(false)
                .HasColumnName("maHoatDong");
            entity.Property(e => e.MucDiemThuong).HasColumnName("mucDiemThuong");
            entity.Property(e => e.TenHoatDong)
                .HasMaxLength(255)
                .HasColumnName("tenHoatDong");
            entity.Property(e => e.TrangThai)
                .HasDefaultValue(true)
                .HasColumnName("trangThai");
        });

        modelBuilder.Entity<Thongtinchua>(entity =>
        {
            entity.HasKey(e => e.MaThongTin).HasName("PK__THONGTIN__63FCB54A18E0A1B7");

            entity.ToTable("THONGTINCHUA");

            entity.Property(e => e.MaThongTin).HasColumnName("maThongTin");
            entity.Property(e => e.DanhMuc)
                .HasMaxLength(255)
                .HasColumnName("danhMuc");
            entity.Property(e => e.HinhAnh)
                .HasMaxLength(255)
                .HasColumnName("hinhAnh");
            entity.Property(e => e.MaNguoiTao).HasColumnName("maNguoiTao");
            entity.Property(e => e.NgayCapNhat)
                .HasDefaultValueSql("(CONVERT([date],getdate()))")
                .HasColumnName("ngayCapNhat");
            entity.Property(e => e.NoiDung).HasColumnName("noiDung");
            entity.Property(e => e.TieuDe)
                .HasMaxLength(255)
                .HasColumnName("tieuDe");
            entity.Property(e => e.TrangThai)
                .HasDefaultValue(true)
                .HasColumnName("trangThai");

            entity.HasOne(d => d.MaNguoiTaoNavigation).WithMany(p => p.Thongtinchuas)
                .HasForeignKey(d => d.MaNguoiTao)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThongTinChua_NguoiDung");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
