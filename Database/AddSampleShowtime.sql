USE CinemaTix;
GO
-- Tao 1 suat chi nhanh luc 19:00 neu chua co suat tuong lai cho phim mau.
INSERT INTO Showtimes (MovieID, ShowDate, StartTime, EndTime, Price)
SELECT TOP 1 MovieID,
       CASE WHEN CAST(GETDATE() AS TIME) < '19:00'
            THEN CAST(GETDATE() AS DATE)
            ELSE DATEADD(DAY, 1, CAST(GETDATE() AS DATE)) END,
       '19:00', '22:01', 90000
FROM Movies
WHERE MovieName = N'Avengers: Endgame Encore'
  AND NOT EXISTS (
      SELECT 1 FROM Showtimes
      WHERE MovieID = Movies.MovieID
        AND (ShowDate > CAST(GETDATE() AS DATE)
             OR (ShowDate = CAST(GETDATE() AS DATE) AND StartTime > CAST(GETDATE() AS TIME)))
  );
GO
