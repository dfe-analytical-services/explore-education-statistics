IF NOT EXISTS 
   (
     SELECT name FROM master.dbo.sysdatabases 
    WHERE name = N'content'
    )
BEGIN
    CREATE DATABASE [content]
    -- Match the compatibility level of the Azure SQL databases
    ALTER DATABASE [content] SET COMPATIBILITY_LEVEL = 150
    SELECT 'content database has been created'
END;

IF NOT EXISTS 
   (
     SELECT name FROM master.dbo.sysdatabases 
    WHERE name = N'statistics'
    )
BEGIN
    CREATE DATABASE [statistics]
    -- Match the compatibility level of the Azure SQL databases
    ALTER DATABASE [statistics] SET COMPATIBILITY_LEVEL = 150
    SELECT 'statistics database has been created'
END;