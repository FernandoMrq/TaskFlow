-- Creates application database when connected to master (see migrator).
IF DB_ID(N'TaskFlow') IS NULL
BEGIN
    DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE TaskFlow';
    EXEC (@sql);
END
