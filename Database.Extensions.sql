USE HotelManagement;
GO
IF OBJECT_ID(N'dbo.LichLamViec', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.LichLamViec
    (
        Id INT IDENTITY(1,1) PRIMARY KEY,
        MaNV NVARCHAR(5) NOT NULL,
        BatDau DATETIME2 NOT NULL,
        KetThuc DATETIME2 NOT NULL,
        Ca NVARCHAR(30) NOT NULL,
        GhiChu NVARCHAR(200) NULL,
        CONSTRAINT FK_LichLamViec_NhanVien FOREIGN KEY (MaNV) REFERENCES dbo.NhanVien(MaNV),
        CONSTRAINT CK_LichLamViec_ThoiGian CHECK (KetThuc > BatDau)
    );
END;
