USE TamChucCulturalDB;
GO

-- 1. Thêm cột vaiTro cho bảng NGUOI_DUNG (idempotent - chạy nhiều lần vẫn an toàn)
IF COL_LENGTH('dbo.NGUOI_DUNG', 'vaiTro') IS NULL
BEGIN
    ALTER TABLE dbo.NGUOI_DUNG
    ADD vaiTro NVARCHAR(50) NOT NULL
        CONSTRAINT DF_NGUOI_DUNG_vaiTro DEFAULT N'User';
END
GO

-- 2. Đảm bảo giá trị vaiTro hợp lệ ('User', 'Admin', 'QuanTri')
IF NOT EXISTS (
    SELECT 1
    FROM sys.check_constraints
    WHERE name = 'CK_NGUOI_DUNG_vaiTro'
      AND parent_object_id = OBJECT_ID('dbo.NGUOI_DUNG')
)
BEGIN
    ALTER TABLE dbo.NGUOI_DUNG
    ADD CONSTRAINT CK_NGUOI_DUNG_vaiTro
        CHECK (vaiTro IN (N'User', N'Admin', N'QuanTri'));
END
GO

-- 3. Ví dụ nâng quyền một tài khoản có sẵn lên Admin (bỏ comment và sửa email khi cần):
-- UPDATE dbo.NGUOI_DUNG
-- SET vaiTro = N'Admin'
-- WHERE Email = N'admin@tamchuc.local';
-- GO

-- Lưu ý: Mật khẩu mới đăng ký qua POST /api/auth/register được băm bằng PBKDF2 (PasswordHasher).
-- Các tài khoản cũ lưu mật khẩu dạng chữ thuần cần đăng ký mới hoặc cập nhật lại hash hợp lệ.
