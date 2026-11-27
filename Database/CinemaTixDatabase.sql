-- Chỉ chạy khi CHƯA có database CinemaTix. Không chạy lại trên dữ liệu cũ.
-- Admin mẫu: nxb / 12345678 (mật khẩu đã băm PBKDF2).
CREATE DATABASE CinemaTix;
GO
USE CinemaTix;
GO

-- 1. Phim
CREATE TABLE Movies (
    MovieID INT IDENTITY(1,1) PRIMARY KEY,
    MovieName NVARCHAR(200) NOT NULL,
    Duration INT NOT NULL CHECK (Duration > 0),
    Genre NVARCHAR(100), ReleaseDate DATE, Status NVARCHAR(50),
    Description NVARCHAR(MAX), Image NVARCHAR(255)
);

-- 2. Tài khoản
CREATE TABLE Users (
    UserID INT IDENTITY(1,1) PRIMARY KEY,
    Username NVARCHAR(50) NOT NULL UNIQUE,
    Password NVARCHAR(100) NOT NULL,
    Role NVARCHAR(20) NOT NULL CHECK (Role IN (N'Admin',N'User'))
);

-- 3. Suất chiếu
CREATE TABLE Showtimes (
    ShowtimeID INT IDENTITY(1,1) PRIMARY KEY,
    MovieID INT NOT NULL REFERENCES Movies(MovieID),
    ShowDate DATE NOT NULL, StartTime TIME NOT NULL, EndTime TIME NOT NULL,
    Price DECIMAL(10,2) NOT NULL CHECK (Price > 0),
    CONSTRAINT CK_Showtimes_Time CHECK (EndTime > StartTime)
);

-- 4. Ghế
CREATE TABLE Seats (
    SeatID INT IDENTITY(1,1) PRIMARY KEY,
    SeatName VARCHAR(10) NOT NULL UNIQUE,
    SeatRow VARCHAR(5) NOT NULL,
    SeatNumber INT NOT NULL
);

-- 5. Đơn đặt vé
CREATE TABLE Bookings (
    BookingID INT IDENTITY(1,1) PRIMARY KEY,
    UserID INT NULL CONSTRAINT FK_Bookings_Users REFERENCES Users(UserID), -- NULL cho đơn cũ
    CustomerName NVARCHAR(100) NOT NULL,
    Phone VARCHAR(20) NOT NULL,
    BookingDate DATETIME NOT NULL DEFAULT GETDATE(),
    TotalAmount DECIMAL(10,2) NOT NULL,
    PaymentMethod NVARCHAR(50) NOT NULL DEFAULT N'Chuyển khoản',
    PaymentStatus NVARCHAR(50) NOT NULL DEFAULT N'Chưa thanh toán'
);

-- 6. Chi tiết vé. UNIQUE ngăn bán một ghế hai lần trong cùng suất chiếu.
CREATE TABLE Tickets (
    TicketID INT IDENTITY(1,1) PRIMARY KEY,
    BookingID INT NOT NULL REFERENCES Bookings(BookingID),
    ShowtimeID INT NOT NULL REFERENCES Showtimes(ShowtimeID),
    SeatID INT NOT NULL REFERENCES Seats(SeatID),
    Price DECIMAL(10,2) NOT NULL,
    CONSTRAINT UQ_Tickets_Showtime_Seat UNIQUE (ShowtimeID,SeatID)
);

INSERT INTO Movies (MovieName,Duration,Genre,ReleaseDate,Status,Description,Image)
VALUES (N'Avengers: Endgame Encore',181,N'Hành động, Phiêu lưu, Khoa học viễn tưởng',
        '2026-10-30',N'Đang chiếu',N'Avengers: Endgame Encore là phiên bản chiếu lại của bộ phim Avengers: Endgame.',
        N'avengers-endgame-encore.jpg');

INSERT INTO Users (Username,Password,Role)
VALUES (N'nxb',
        N'PBKDF2$100000$G/KNjT9Oyx5afJg1C3HTvQ==$8GhJSL9bDlBcrjU6CPIINED7Hk79DGIjRMkOvFIZwZk=',
        N'Admin');

-- 40 ghế: A1-A8, B1-B8, C1-C8, D1-D8, E1-E8.
INSERT INTO Seats (SeatName,SeatRow,SeatNumber) VALUES
('A1','A',1), ('A2','A',2), ('A3','A',3), ('A4','A',4),
('A5','A',5), ('A6','A',6), ('A7','A',7), ('A8','A',8),
('B1','B',1), ('B2','B',2), ('B3','B',3), ('B4','B',4),
('B5','B',5), ('B6','B',6), ('B7','B',7), ('B8','B',8),
('C1','C',1), ('C2','C',2), ('C3','C',3), ('C4','C',4),
('C5','C',5), ('C6','C',6), ('C7','C',7), ('C8','C',8),
('D1','D',1), ('D2','D',2), ('D3','D',3), ('D4','D',4),
('D5','D',5), ('D6','D',6), ('D7','D',7), ('D8','D',8),
('E1','E',1), ('E2','E',2), ('E3','E',3), ('E4','E',4),
('E5','E',5), ('E6','E',6), ('E7','E',7), ('E8','E',8);

-- Suất chiếu mẫu 19:00, giá 90.000đ; nếu giờ đã qua thì dùng ngày mai.
INSERT INTO Showtimes (MovieID,ShowDate,StartTime,EndTime,Price)
SELECT TOP 1 MovieID,
       CASE WHEN CAST(GETDATE() AS time) < '19:00'
            THEN CAST(GETDATE() AS date)
            ELSE DATEADD(day,1,CAST(GETDATE() AS date)) END,
       '19:00','22:01',90000
FROM Movies WHERE MovieName=N'Avengers: Endgame Encore'
  AND NOT EXISTS (SELECT 1 FROM Showtimes
                  WHERE MovieID=Movies.MovieID AND ShowDate>=CAST(GETDATE() AS date));
GO
