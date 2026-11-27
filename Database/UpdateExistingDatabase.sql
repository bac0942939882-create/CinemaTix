-- DUNG CHO DATABASE CINEMATIX DA CO (khong xoa phim, ghe hay ve).
-- Hay SAO LUU database truoc khi chay. Chi can chay mot lan.
USE CinemaTix;
GO

-- Gan moi don ve moi voi tai khoan dang nhap; ve cu de UserID = NULL.
IF COL_LENGTH('dbo.Bookings', 'UserID') IS NULL
    ALTER TABLE dbo.Bookings ADD UserID INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = 'FK_Bookings_Users')
    ALTER TABLE dbo.Bookings WITH CHECK
    ADD CONSTRAINT FK_Bookings_Users FOREIGN KEY (UserID) REFERENCES dbo.Users(UserID);
GO

-- Chi doi mat khau ADMIN MAU cu (123456) sang 12345678 theo yeu cau de tai.
-- Neu nxb da doi mat khau thi khong ghi de.
UPDATE dbo.Users
SET Password = N'PBKDF2$100000$G/KNjT9Oyx5afJg1C3HTvQ==$8GhJSL9bDlBcrjU6CPIINED7Hk79DGIjRMkOvFIZwZk='
WHERE Username = N'nxb' AND Role = N'Admin' AND Password = N'123456';
GO

-- Cac tai khoan cu khac se duoc bam mat khau tu dong sau lan dang nhap dau.
SELECT 'Movies' AS Bang, COUNT(*) AS SoDong FROM dbo.Movies
UNION ALL SELECT 'Users', COUNT(*) FROM dbo.Users
UNION ALL SELECT 'Showtimes', COUNT(*) FROM dbo.Showtimes
UNION ALL SELECT 'Seats', COUNT(*) FROM dbo.Seats
UNION ALL SELECT 'Bookings', COUNT(*) FROM dbo.Bookings
UNION ALL SELECT 'Tickets', COUNT(*) FROM dbo.Tickets;
GO
