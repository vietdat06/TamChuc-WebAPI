CREATE DATABASE TamChucCulturalDB;
GO
USE TamChucCulturalDB;
GO

-- 1. Người dùng
CREATE TABLE dbo.NGUOI_DUNG (
    maNguoiDung     INT IDENTITY(1,1) PRIMARY KEY,
    hoTen           NVARCHAR(255) NOT NULL,
    Email           NVARCHAR(255) NOT NULL UNIQUE,
    matKhau         NVARCHAR(255) NOT NULL,
    soDienThoai     VARCHAR(15)   NULL,
    vaiTro          NVARCHAR(50)  NOT NULL DEFAULT N'User'
        CONSTRAINT CK_NGUOI_DUNG_vaiTro CHECK (vaiTro IN (N'User', N'Admin', N'QuanTri')),
    tongDiemCongDuc INT           NOT NULL DEFAULT 0,
    trangThai       BIT           NOT NULL DEFAULT 1,
    ngayTao         DATE          NOT NULL DEFAULT CONVERT(date, GETDATE())
);

-- 2. Thông tin chùa
CREATE TABLE dbo.THONGTINCHUA (
    maThongTin  INT IDENTITY(1,1) PRIMARY KEY,
    maNguoiTao  INT           NOT NULL CONSTRAINT FK_ThongTinChua_NguoiDung REFERENCES dbo.NGUOI_DUNG(maNguoiDung),
    tieuDe      NVARCHAR(255) NOT NULL,
    danhMuc     NVARCHAR(255) NOT NULL,
    noiDung     NVARCHAR(MAX) NOT NULL,
    hinhAnh     NVARCHAR(255) NULL,
    ngayCapNhat DATE          NOT NULL DEFAULT CONVERT(date, GETDATE()),
    trangThai   BIT           NOT NULL DEFAULT 1
);

-- 3. Bài giảng & Video Phật pháp
CREATE TABLE dbo.BAIGIANG_VIDEO (
    maNoiDung     INT IDENTITY(1,1) PRIMARY KEY,
    maNguoiDang   INT           NOT NULL CONSTRAINT FK_BaiGiang_NguoiDung REFERENCES dbo.NGUOI_DUNG(maNguoiDung),
    tieuDe        NVARCHAR(255) NOT NULL,
    tenGiangSu    NVARCHAR(255) NULL,
    loaiNoiDung   NVARCHAR(255) NOT NULL,
    thoiLuong     INT           NULL,
    hinhAnh       NVARCHAR(255) NULL,
    duongDanTep   NVARCHAR(255) NULL,
    noiDungVanBan NVARCHAR(MAX) NULL,
    luotXem       INT           NOT NULL DEFAULT 0,
    trangThai     BIT           NOT NULL DEFAULT 1
);

-- 4. Lịch sử xem bài giảng
CREATE TABLE dbo.LICHSUXEM (
    maLichSuXem INT IDENTITY(1,1) PRIMARY KEY,
    maNguoiDung INT     NULL CONSTRAINT FK_LichSuXem_NguoiDung REFERENCES dbo.NGUOI_DUNG(maNguoiDung),
    maNoiDung   INT     NOT NULL CONSTRAINT FK_LichSuXem_BaiGiang REFERENCES dbo.BAIGIANG_VIDEO(maNoiDung),
    thoiGianXem TIME(7) NOT NULL
);

-- 5. Kho quẻ xăm
CREATE TABLE dbo.QUE (
    maQue        INT IDENTITY(1,1) PRIMARY KEY,
    soQue        INT           NOT NULL UNIQUE,
    tenQue       NVARCHAR(255) NOT NULL UNIQUE,
    loaiQue      NVARCHAR(255) NOT NULL,
    noiDung      NVARCHAR(MAX) NOT NULL,
    loiGiaiNghia NVARCHAR(MAX) NOT NULL,
    trangThai    BIT           NOT NULL DEFAULT 1
);

-- 6. Lịch sử rút quẻ
CREATE TABLE dbo.LICHSU_RUTQUE (
    maRutQue     INT IDENTITY(1,1) PRIMARY KEY,
    maNguoiDung  INT           NOT NULL CONSTRAINT FK_LichSuRutQue_NguoiDung REFERENCES dbo.NGUOI_DUNG(maNguoiDung),
    maQue        INT           NOT NULL CONSTRAINT FK_LichSuRutQue_Que REFERENCES dbo.QUE(maQue),
    loiCauNguyen NVARCHAR(255) NULL,
    thoiGianRut  DATE          NOT NULL DEFAULT CONVERT(date, GETDATE())
);

-- 7. Lịch sử dâng hương
CREATE TABLE dbo.LICHSU_DANGHUONG (
    maDangHuong   INT IDENTITY(1,1) PRIMARY KEY,
    maNguoiDung   INT           NOT NULL CONSTRAINT FK_LichSuDangHuong_NguoiDung REFERENCES dbo.NGUOI_DUNG(maNguoiDung),
    khuVucTho     NVARCHAR(255) NOT NULL,
    loaiHuong     NVARCHAR(255) NOT NULL,
    loiKhanNguyen NVARCHAR(255) NULL,
    thoiGianDang  DATE          NOT NULL DEFAULT CONVERT(date, GETDATE())
);

-- 8. Lịch sử tu tập (gõ mõ / đếm tràng hạt)
CREATE TABLE dbo.LICHSU_TUTAP (
    maTuTap             INT IDENTITY(1,1) PRIMARY KEY,
    maNguoiDung         INT           NOT NULL CONSTRAINT FK_LichSuTuTap_NguoiDung REFERENCES dbo.NGUOI_DUNG(maNguoiDung),
    loaiHinh            NVARCHAR(255) NOT NULL,
    soLanGoHoacTrangHat INT           NOT NULL,
    thoiLuongPhien      INT           NULL,
    thoiGianThucHien    DATE          NOT NULL DEFAULT CONVERT(date, GETDATE())
);

-- 9. Quy tắc tính điểm công đức
CREATE TABLE dbo.QUYTAC_CONGDUC (
    maQuyTac        INT IDENTITY(1,1) PRIMARY KEY,
    maHoatDong      VARCHAR(255)  NOT NULL UNIQUE,
    tenHoatDong     NVARCHAR(255) NOT NULL,
    mucDiemThuong   INT           NOT NULL,
    gioiHanLuotNgay INT           NOT NULL DEFAULT 1,
    trangThai       BIT           NOT NULL DEFAULT 1
);

-- 10. Lịch sử công đức
CREATE TABLE dbo.LICHSU_CONGDUC (
    maLichSu         INT IDENTITY(1,1) PRIMARY KEY,
    maNguoiDung      INT           NOT NULL CONSTRAINT FK_LichSuCongDuc_NguoiDung REFERENCES dbo.NGUOI_DUNG(maNguoiDung),
    maQuyTac         INT           NOT NULL CONSTRAINT FK_LichSuCongDuc_QuyTac REFERENCES dbo.QUYTAC_CONGDUC(maQuyTac),
    diemCongDuc      INT           NOT NULL,
    ghiChu           NVARCHAR(255) NOT NULL,
    thoiGianTichDiem DATE          NOT NULL DEFAULT CONVERT(date, GETDATE())
);
GO

-- Dữ liệu quy tắc công đức (khớp đúng mã hoạt động trong Services)
INSERT INTO dbo.QUYTAC_CONGDUC (maHoatDong, tenHoatDong, mucDiemThuong, gioiHanLuotNgay, trangThai) VALUES
('DANG_HUONG',    N'Dâng hương trực tuyến', 10, 3, 1),
('GO_MO',         N'Gõ mõ tỉnh tâm',         5, 5, 1),
('DEM_TRANG_HAT', N'Đếm tràng hạt',          5, 5, 1),
('RUT_QUE',       N'Rút quẻ đầu năm',       10, 2, 1);

-- Dữ liệu mẫu ban đầu để hiển thị ngay trên giao diện
INSERT INTO dbo.NGUOI_DUNG (hoTen, Email, matKhau, vaiTro)
VALUES (N'Ban Quản Trị Chùa', N'system@tamchuc.local', N'SEED_ONLY', N'Admin');

DECLARE @adminId INT = SCOPE_IDENTITY();

INSERT INTO dbo.THONGTINCHUA (maNguoiTao, tieuDe, danhMuc, noiDung) VALUES
-- 1. Giới thiệu tổng quan
(@adminId, N'Tổng quan quần thể danh thắng tâm linh Chùa Tam Chúc', N'Giới thiệu tổng quan',
 N'Chùa Tam Chúc tọa lạc tại thị trấn Ba Sao, huyện Kim Bảng, tỉnh Hà Nam, cách trung tâm Thủ đô Hà Nội khoảng 60 km về phía Nam. Quần thể du lịch văn hóa – tâm linh có tổng diện tích khoảng 5.100 ha, gồm gần 1.000 ha mặt hồ tự nhiên, 3.000 ha núi đá vôi và rừng tự nhiên cùng các thung lũng rộng lớn.' + CHAR(10) + CHAR(10) +
 N'• Thế địa phong thủy: Chùa tọa lạc theo thế "tựa sơn hướng thủy" độc đáo — phía sau là dãy núi Thất Tinh với 7 đỉnh núi cao sừng sững, phía trước là hồ Lục Nhạc rộng mênh mông với 6 quả núi đá nhỏ nổi lên giữa làn nước trong xanh.' + CHAR(10) +
 N'• Vị thế văn hóa quốc tế: Chùa Tam Chúc là nơi đăng cai tổ chức thành công Đại lễ Phật đản Liên Hợp Quốc Vesak 2019 với sự tham dự của hàng nghìn tăng ni, Phật tử và đại biểu đến từ hơn 110 quốc gia.' + CHAR(10) +
 N'• Điểm kết nối du lịch: Nằm trên tuyến hành hương liên hoàn kết nối Chùa Hương (Hà Nội) – Chùa Tam Chúc (Hà Nam) – Chùa Bái Đính & Tràng An (Ninh Bình).'),

(@adminId, N'Hồ Lục Nhạc & Cảnh quan sinh thái Ba Sao', N'Giới thiệu tổng quan',
 N'Hồ Lục Nhạc (còn gọi là hồ Tam Chúc) rộng khoảng 600 ha mặt nước, ôm trọn lấy mặt tiền quần thể chùa và nối liền khu nhà khách Thủy Đình với Cổng Tam Quan Nội.' + CHAR(10) + CHAR(10) +
 N'• Sáu quả núi giữa hồ: Giữa mặt hồ phẳng lặng nổi lên 6 hòn đảo nhỏ xanh ngắt, gắn với truyền thuyết sáu quả chuông trời giáng xuống tạo thành danh thắng "Tiền Lục Nhạc".' + CHAR(10) +
 N'• Mùa sen nở & cảnh sắc bốn mùa: Vào mùa hè (tháng 5 – tháng 7), đầm sen ven hồ nở rộ ngát hương; sáng sớm và chiều tà sương bảng lảng trên núi đá vôi tạo nên khung cảnh thanh tịnh như chốn bồng lai.' + CHAR(10) +
 N'• Trải nghiệm du thuyền: Du khách có thể đi du thuyền xuyên qua lòng hồ Lục Nhạc khoảng 15 phút để ngắm trọn dãy Thất Tinh phản chiếu xuống mặt nước trước khi đặt chân tới Tam Quan Nội.'),

-- 2. Lịch sử hình thành
(@adminId, N'5 mốc lịch sử hơn 1.000 năm & Truyền thuyết Tiền Lục Nhạc – Hậu Thất Tinh', N'Lịch sử hình thành',
 N'Chùa Tam Chúc mang trong mình chiều sâu lịch sử hơn một thiên niên kỷ gắn liền với vùng đất cổ Ba Sao – Hà Nam qua 5 dấu mốc tiêu biểu:' + CHAR(10) + CHAR(10) +
 N'1. Thế kỷ X (Thời nhà Đinh): Chùa cổ Tam Chúc được xây dựng, gắn với dấu ấn tu hành và hành đạo của Thiền sư Nguyễn Minh Không cùng tín ngưỡng Phật giáo buổi đầu độc lập.' + CHAR(10) +
 N'2. Truyền thuyết "Tiền Lục Nhạc – Hậu Thất Tinh": Tương truyền trên núi Thất Tinh xưa có 7 ngôi sao sáng đêm ngày; sau khi có người tìm cách đục lấy 4 ngôi sao, chỉ còn 3 ngôi sao tỏa sáng nên ngôi chùa cổ mang tên "Chùa Ba Sao".' + CHAR(10) +
 N'3. Giai đoạn bảo tồn chùa cổ: Trải qua biến thiên lịch sử và chiến tranh, dấu tích nền chùa cổ bên sườn núi vẫn được người dân Ba Sao gìn giữ như chốn linh thiêng của địa phương.' + CHAR(10) +
 N'4. Giai đoạn phục dựng quy mô lớn (2001 – 2019): Quần thể chùa Tam Chúc mới được đầu tư xây dựng trên quy mô hàng nghìn hecta với sự góp công của hàng nghìn nghệ nhân Phật giáo Việt Nam, Ấn Độ, Indonesia và Sri Lanka.' + CHAR(10) +
 N'5. Tháng 5/2019 đến nay: Trở thành trung tâm tổ chức Đại lễ Vesak Liên Hợp Quốc 2019 và là điểm đến chiêm bái, tu tập hàng đầu Việt Nam.'),

(@adminId, N'Chùa cổ Ba Sao & Lễ hội khai xuân truyền thống', N'Lịch sử hình thành',
 N'Bên cạnh quần thể kiến trúc mới tráng lệ, vùng đất Ba Sao vẫn lưu giữ nhiều nét sinh hoạt tín ngưỡng dân gian lâu đời.' + CHAR(10) + CHAR(10) +
 N'• Lễ hội Chùa Tam Chúc: Diễn ra chính thức vào ngày 12 tháng Giêng âm lịch hằng năm và kéo dài suốt mùa xuân, cầu cho quốc thái dân an, mưa thuận gió hòa, mùa màng bội thu.' + CHAR(10) +
 N'• Nghi lễ rước nước thiêng: Điểm nhấn đặc sắc của ngày khai hội là đoàn thuyền rồng rước nước từ giữa hồ Lục Nhạc lên chùa để thực hiện nghi thức mộc dục trang nghiêm.' + CHAR(10) +
 N'• Văn hóa tu tập: Chùa thường xuyên tổ chức các khóa tu mùa hè, pháp hội cầu an, lễ Vu Lan báo hiếu và các buổi thuyết giảng Phật pháp dành cho đông đảo Phật tử thập phương.'),

-- 3. Kiến trúc và các khu vực (6 công trình chính trên trục thần đạo)
(@adminId, N'Cổng Tam Quan (Tam Quan Ngoại & Tam Quan Nội)', N'Kiến trúc và các khu vực',
 N'Cổng Tam Quan là công trình mở đầu cho trục thần đạo Tam Bảo, biểu trưng cho "Tam giải thoát môn" (Không – Vô tướng – Vô tác) trong Phật giáo.' + CHAR(10) + CHAR(10) +
 N'• Tam Quan Ngoại: Nằm ngay khu vực đón khách gần Nhà khách Thủy Đình, nơi du khách làm thủ tục lên xe điện hoặc xuống bến du thuyền qua hồ Lục Nhạc.' + CHAR(10) +
 N'• Tam Quan Nội: Nằm phía bên kia hồ nước, thiết kế 3 tầng mái cong truyền thống, vươn cao uy nghi với hệ cột gỗ lớn và ngói mũi hài đỏ thẫm.' + CHAR(10) +
 N'• Ý nghĩa: Bước qua Cổng Tam Quan là bước từ cõi trần tục vào không gian thanh tịnh của đạo tràng, nhắc nhở người hành hương buông bỏ phiền não.'),

(@adminId, N'Vườn Cột Kinh Khổng Lồ', N'Kiến trúc và các khu vực',
 N'Nằm ngay sau Cổng Tam Quan Nội và trước Điện Quan Âm, Vườn Cột Kinh là một trong những hạng mục kiến trúc mang tính biểu tượng độc đáo nhất tại Chùa Tam Chúc.' + CHAR(10) + CHAR(10) +
 N'• Quy mô ấn tượng: Gồm 32 cột kinh bằng đá xanh Thanh Hóa nguyên khối, mỗi cột cao 13,5 m, rộng khoảng 2 m và nặng xấp xỉ 200 tấn.' + CHAR(10) +
 N'• Nghệ thuật chạm khắc: Thân cột khắc họa tinh xảo hơn 1.000 lời Phật dạy trích từ kinh điển, trên đỉnh là búp sen thanh cao và dưới chân là bệ đài sen vững chãi, kế thừa cảm hứng từ cột kinh đá thời Đinh ở Hoa Lư.' + CHAR(10) +
 N'• Không gian chiêm bái: Khoảng sân rộng mở hướng thẳng về hồ Lục Nhạc, là nơi lý tưởng để du khách dừng chân ngắm cảnh và đọc suy ngẫm các câu kinh.'),

(@adminId, N'Điện Quan Âm', N'Kiến trúc và các khu vực',
 N'Điện Quan Âm là ngôi điện đầu tiên trong cụm Tam Điện trên trục thần đạo, mang vẻ đẹp từ bi và tinh xảo.' + CHAR(10) + CHAR(10) +
 N'• Pho tượng trung tâm: Tôn trí tượng Quan Thế Âm Bồ Tát bằng đồng nguyên khối nặng khoảng 100 tấn, gương mặt hiền hòa, tay cầm nhành dương liễu và bình cam lộ cứu độ chúng sinh.' + CHAR(10) +
 N'• 8.500 bức phù điêu đá núi lửa: Toàn bộ bốn bức tường bên trong điện được ốp ghép thủ công từ 8.500 tấm phù điêu bằng đá núi lửa Indonesia, tái hiện sinh động các câu chuyện về lòng từ bi và sự hóa thân độ thế của Đức Quan Âm.' + CHAR(10) +
 N'• Ý nghĩa hành hương: Phật tử thường dừng chân tại Điện Quan Âm để cầu bình an, sức khỏe và sự che chở cho gia đình.'),

(@adminId, N'Điện Pháp Chủ (Điện Giáo Chủ)', N'Kiến trúc và các khu vực',
 N'Nằm ở vị trí trung tâm cao hơn Điện Quan Âm, Điện Pháp Chủ (hay Điện Giáo Chủ) mang kết cấu hai tầng mái cong đồ sộ, cao khoảng 31 m với diện tích sàn gần 3.000 m².' + CHAR(10) + CHAR(10) +
 N'• Tượng Phật Thích Ca Mâu Ni: Thờ pho tượng Đức Phật Thích Ca bằng đồng nguyên khối nặng tới 150 tấn — một trong những pho tượng Phật bằng đồng lớn nhất Đông Nam Á.' + CHAR(10) +
 N'• 4 bức phù điêu khổng lồ: Bao quanh tường điện là 4 bức phù điêu đá núi lửa cỡ lớn kể lại bốn giai đoạn trọng đại trong cuộc đời Đức Phật: Đản sinh, Thành đạo, Chuyển pháp luân thuyết pháp và Nhập Niết-bàn.' + CHAR(10) +
 N'• Không gian uy nghiêm: Ánh sáng tự nhiên kết hợp đèn đồng tạo nên bầu không khí trang nghiêm, sâu lắng cho các nghi lễ tụng kinh.'),

(@adminId, N'Điện Tam Thế', N'Kiến trúc và các khu vực',
 N'Điện Tam Thế là công trình lớn nhất trong cụm Tam Điện, tọa lạc ở bậc cao nhất trước khi lên núi Thất Tinh, với chiều cao 39 m, diện tích mặt sàn 5.400 m² và sức chứa lên tới 5.000 Phật tử cùng hành lễ.' + CHAR(10) + CHAR(10) +
 N'• Tam Thế Phật: Tôn trí ba pho tượng Phật bằng đồng đen nguyên khối đại diện cho Quá khứ – Hiện tại – Vị lai, mỗi pho nặng khoảng 80 tấn; phía sau mỗi tượng là cánh sen mạ vàng lộng lẫy.' + CHAR(10) +
 N'• 12.000 bức phù điêu đá núi lửa: Khắc họa cảnh giới chư Phật, Bồ Tát và các tích truyện Phật giáo cổ truyền.' + CHAR(10) +
 N'• Cây Bồ Đề 217 tuổi: Trước sân điện trồng cây Bồ Đề quý được chiết từ cây Bồ Đề thiêng Jaya Sri Maha Bodhi (Sri Lanka) và vạc đồng đen khổng lồ chạm khắc các danh lam cổ tự Việt Nam.'),

(@adminId, N'Chùa Ngọc (Đàn Tế Trời trên đỉnh Thất Tinh)', N'Kiến trúc và các khu vực',
 N'Chùa Ngọc (còn gọi là Đàn Tế Trời) tọa lạc uy nghi trên đỉnh núi Thất Tinh ở độ cao 468 m so với mực nước biển, là điểm dừng chân cao nhất và linh thiêng nhất của hành trình chiêm bái.' + CHAR(10) + CHAR(10) +
 N'• Hành trình 299 bậc đá: Từ sân sau Điện Tam Thế, du khách leo qua 299 bậc đá uốn lượn xuyên qua tán cây xanh mát (mất khoảng 15 – 20 phút đi chậm) để lên tới đỉnh.' + CHAR(10) +
 N'• Kiến trúc đá granite đỏ Ấn Độ: Chùa cao 15 m, diện tích 36 m², được các nghệ nhân Ấn Độ chế tác và lắp ghép hoàn toàn bằng những phiến đá granite đỏ nặng hàng nghìn tấn theo kỹ thuật mộng đá cổ truyền, không dùng xi măng hay keo kết dính.' + CHAR(10) +
 N'• Pho tượng hồng ngọc & Toàn cảnh 360°: Bên trong tôn trí pho tượng Phật A Di Đà bằng hồng ngọc nặng khoảng 4 tấn. Từ sân Chùa Ngọc có thể phóng tầm mắt bao quát trọn vẹn Điện Tam Thế, hồ Lục Nhạc và núi non Ba Sao hùng vĩ.'),

-- 4. Thời gian mở cửa
(@adminId, N'Khung giờ mở cửa chính điện, Chùa Ngọc & các hạng mục', N'Thời gian mở cửa',
 N'Chùa Tam Chúc mở cửa đón du khách và Phật tử chiêm bái tự do tất cả các ngày trong tuần, kể cả ngày lễ và cuối tuần.' + CHAR(10) + CHAR(10) +
 N'• Giờ mở cửa toàn khu vực: 06:00 – 21:00 hằng ngày (không thu phí vé vào cổng chùa).' + CHAR(10) +
 N'• Giờ hoạt động bến thuyền & xe điện: 06:00 – 18:00 hằng ngày (mùa lễ hội có thể kéo dài đến 19:00).' + CHAR(10) +
 N'• Khu vực Chùa Ngọc (đỉnh Thất Tinh): Khuyến nghị bắt đầu leo bậc đá trước 17:00 để đảm bảo ánh sáng và an toàn khi xuống núi.' + CHAR(10) +
 N'• Khung giờ đẹp nhất: Buổi sáng sớm (06:30 – 09:30) không khí mát lành, ít đông đúc; hoặc buổi chiều (15:00 – 18:30) để ngắm hoàng hôn trên hồ Lục Nhạc và hệ thống đèn chiếu sáng về đêm tại cụm Tam Điện.'),

(@adminId, N'Hướng dẫn di chuyển bằng du thuyền hồ Lục Nhạc & tuyến xe điện', N'Thời gian mở cửa',
 N'Do quần thể rộng lớn, từ Nhà khách Thủy Đình vào tới khu vực chính điện dài khoảng 4 km, du khách có thể lựa chọn hai phương tiện di chuyển chính:' + CHAR(10) + CHAR(10) +
 N'• Tuyến du thuyền hồ Lục Nhạc: Xuất phát từ bến thuyền Thủy Đình, di chuyển khoảng 15 – 20 phút qua 6 hòn đảo giữa hồ tới thẳng Cổng Tam Quan Nội. Phù hợp nhất để ngắm toàn cảnh non nước.' + CHAR(10) +
 N'• Tuyến xe điện khứ hồi: Xuất phát liên tục mỗi 5 – 10 phút từ khu vực Thủy Đình đi dọc đường ven hồ vào Tam Quan Nội (khoảng 10 phút), đồng thời có tuyến trung chuyển hỗ trợ người cao tuổi từ Tam Quan Nội lên gần sân Điện Quan Âm.' + CHAR(10) +
 N'• Gợi ý kết hợp: Nên chọn đi vào bằng du thuyền để thưởng ngoạn mặt hồ và quay ra bằng xe điện để tiết kiệm thời gian.'),

-- 5. Quy định tham quan
(@adminId, N'6 nguyên tắc hành hương & quy định trang phục tại Chùa Tam Chúc', N'Quy định tham quan',
 N'Để giữ gìn sự trang nghiêm nơi cửa Phật và bảo vệ cảnh quan di sản, kính mong quý Phật tử và du khách thực hiện 6 nguyên tắc sau:' + CHAR(10) + CHAR(10) +
 N'1. Trang phục trang nghiêm, lịch sự: Mặc quần dài, áo có tay, kín đáo khi vào các chính điện; không mặc váy ngắn trên đầu gối, áo sát nách hoặc trang phục phản cảm.' + CHAR(10) +
 N'2. Giữ gìn sự thanh tịnh: Đi nhẹ, nói khẽ, chuyển điện thoại sang chế độ im lặng khi bước vào Điện Quan Âm, Điện Pháp Chủ, Điện Tam Thế và Chùa Ngọc.' + CHAR(10) +
 N'3. Thắp hương đúng nơi quy định: Chỉ thắp hương tại các lư hương đặt ngoài sân trước điện; không mang hương đang cháy vào trong chính điện để đảm bảo an toàn phòng cháy chữa cháy.' + CHAR(10) +
 N'4. Bảo vệ hiện vật & công trình: Không sờ chạm, dựa vào tượng Phật, không khắc vẽ lên 32 cột kinh đá hay các bức phù điêu đá núi lửa; không đặt tiền lẻ lên tay tượng hoặc bệ thờ (hãy bỏ vào hòm công đức).' + CHAR(10) +
 N'5. Bảo vệ môi trường sinh thái: Không xả rác bừa bãi, không ném vật lạ xuống hồ Lục Nhạc, không bẻ cành hái hoa trong khuôn viên chùa.' + CHAR(10) +
 N'6. An toàn di chuyển: Tuân thủ hướng dẫn mặc áo phao khi đi thuyền, đi giày thể thao hoặc dép đế mềm khi leo 299 bậc đá lên Chùa Ngọc.'),

-- 6. Bản đồ chỉ dẫn
(@adminId, N'Lộ trình tham quan trục thần đạo & Bản đồ chỉ dẫn khu vực', N'Bản đồ chỉ dẫn',
 N'Quần thể Chùa Tam Chúc được bố trí thẳng hàng theo một trục thần đạo duy nhất từ thấp lên cao, giúp du khách rất dễ định hướng mà không lo bỏ sót công trình nào:' + CHAR(10) + CHAR(10) +
 N'• Chặng 1 – Nhà khách Thủy Đình (Điểm xuất phát): Gửi xe, mua vé thuyền/xe điện, tham quan mô hình tổng thể quần thể và chụp ảnh toàn cảnh hồ Lục Nhạc.' + CHAR(10) +
 N'• Chặng 2 – Qua hồ tới Cổng Tam Quan Nội (15 phút): Đi du thuyền hoặc xe điện dọc ven hồ tới cổng chính.' + CHAR(10) +
 N'• Chặng 3 – Vườn Cột Kinh & Điện Quan Âm (30 phút): Chiêm ngưỡng 32 cột kinh đá xanh và lễ Phật tại Điện Quan Âm.' + CHAR(10) +
 N'• Chặng 4 – Điện Pháp Chủ & Điện Tam Thế (60 phút): Dâng hương, chiêm bái tượng Phật Thích Ca 150 tấn, Tam Thế Phật và cây Bồ Đề thiêng.' + CHAR(10) +
 N'• Chặng 5 – Chùa Ngọc trên đỉnh Thất Tinh (45 – 60 phút): Leo 299 bậc đá chiêm bái tượng Phật hồng ngọc và ngắm toàn cảnh Ba Sao từ trên cao.' + CHAR(10) +
 N'• Tổng thời gian gợi ý: Khoảng 3 – 4 giờ cho toàn bộ hành trình trọn vẹn. Khu vực Thủy Đình và ven sân chùa có đầy đủ nhà vệ sinh, trạm y tế, điểm nghỉ chân và nhà hàng ẩm thực chay.');

INSERT INTO dbo.BAIGIANG_VIDEO (maNguoiDang, tieuDe, tenGiangSu, loaiNoiDung, thoiLuong, duongDanTep, noiDungVanBan) VALUES
(@adminId, N'Kinh Phổ Môn (Bản tụng)', N'Chư Tăng Chùa Tam Chúc', N'Kinh Phật', 15, N'/media/kinh-pho-mon.pdf', N'Nam mô Đại Từ Đại Bi Cứu Khổ Cứu Nạn Quán Thế Âm Bồ Tát...'),
(@adminId, N'An lạc giữa đời thường', N'Thượng tọa Thích Minh Quang', N'Audio Phật pháp', 30, N'/media/an-lac.mp3', N'Bài pháp thoại hướng dẫn giữ tâm bình an, chánh niệm trong đời sống hằng ngày.');

INSERT INTO dbo.QUE (soQue, tenQue, loaiQue, noiDung, loiGiaiNghia) VALUES
(1, N'Hoa Khai Phú Quý', N'Thượng thượng', N'Xuân về hoa nở khắp non sông,' + CHAR(10) + N'Gió thuận buồm xuôi thỏa ước mong.', N'Mọi việc hanh thông, gia đạo bình an, công việc có quý nhân phù trợ.'),
(2, N'Tâm An Đạo Tiến', N'Thượng cát', N'Giữ lòng thanh tịnh tựa liên hoa,' + CHAR(10) + N'Phúc đức theo chân rạng cửa nhà.', N'Nên giữ tâm bình tĩnh, làm việc thiện sẽ gặp nhiều may mắn trong thời gian tới.');
GO