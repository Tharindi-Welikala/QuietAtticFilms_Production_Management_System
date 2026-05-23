-- Quiet Attic Films - Full Database Setup / Migration Script
/* 
  Run this in SQL Server Management Studio against the QuietAttic database. Safe to run on both fresh and 
  existing databases -- it handles both cases.
*/

USE QuietAttic;
GO

-- STEP 1: Create core tables if they don't exist yet.


IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Client' AND xtype='U')
CREATE TABLE Client (
    Client_ID    INT          PRIMARY KEY NOT NULL,
    Client_name  VARCHAR(50),
    Contact_no   VARCHAR(20),
    Client_email VARCHAR(100)
);
GO

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Production' AND xtype='U')
CREATE TABLE Production (
    Production_ID   INT         PRIMARY KEY NOT NULL,
    Production_type VARCHAR(50),
    Production_days INT,
    Client_ID       INT FOREIGN KEY REFERENCES Client(Client_ID)
);
GO

-- STEP 2: Migrate Location table

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Location' AND xtype='U')
BEGIN
    -- Fresh install: create clean schema
    CREATE TABLE Location (
        Location_ID      INT         PRIMARY KEY NOT NULL,
        Location_name    VARCHAR(50),
        Location_address VARCHAR(100)
    );
    PRINT 'Created Location table (fresh).'
END
ELSE
BEGIN
    IF EXISTS (
        SELECT * FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME='Location' AND COLUMN_NAME='Production_ID'
    )
    BEGIN
        DECLARE @fk_loc NVARCHAR(200)
        SELECT @fk_loc = CONSTRAINT_NAME
        FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
        WHERE TABLE_NAME='Location' AND COLUMN_NAME='Production_ID'
        IF @fk_loc IS NOT NULL
            EXEC('ALTER TABLE Location DROP CONSTRAINT ' + @fk_loc)
        ALTER TABLE Location DROP COLUMN Production_ID;
        PRINT 'Dropped Location.Production_ID column.'
    END

    IF EXISTS (
        SELECT * FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME='Location' AND COLUMN_NAME='Property_ID'
    )
    BEGIN
        DECLARE @fk_loc2 NVARCHAR(200)
        SELECT @fk_loc2 = CONSTRAINT_NAME
        FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
        WHERE TABLE_NAME='Location' AND COLUMN_NAME='Property_ID'
        IF @fk_loc2 IS NOT NULL
            EXEC('ALTER TABLE Location DROP CONSTRAINT ' + @fk_loc2)
        ALTER TABLE Location DROP COLUMN Property_ID;
        PRINT 'Dropped Location.Property_ID column.'
    END
END
GO

-- STEP 3: Migrate Property table

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Property' AND xtype='U')
BEGIN
    CREATE TABLE Property (
        Property_ID   INT         PRIMARY KEY NOT NULL,
        Property_name VARCHAR(50),
        Property_type VARCHAR(100)
    );
    PRINT 'Created Property table (fresh).'
END
ELSE
BEGIN
    IF EXISTS (
        SELECT * FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME='Property' AND COLUMN_NAME='Location_ID'
    )
    BEGIN
        DECLARE @fk_prop NVARCHAR(200)
        SELECT @fk_prop = CONSTRAINT_NAME
        FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
        WHERE TABLE_NAME='Property' AND COLUMN_NAME='Location_ID'
        IF @fk_prop IS NOT NULL
            EXEC('ALTER TABLE Property DROP CONSTRAINT ' + @fk_prop)
        ALTER TABLE Property DROP COLUMN Location_ID;
        PRINT 'Dropped Property.Location_ID column.'
    END

    IF EXISTS (
        SELECT * FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME='Property' AND COLUMN_NAME='Production_ID'
    )
    BEGIN
        DECLARE @fk_prop2 NVARCHAR(200)
        SELECT @fk_prop2 = CONSTRAINT_NAME
        FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
        WHERE TABLE_NAME='Property' AND COLUMN_NAME='Production_ID'
        IF @fk_prop2 IS NOT NULL
            EXEC('ALTER TABLE Property DROP CONSTRAINT ' + @fk_prop2)
        ALTER TABLE Property DROP COLUMN Production_ID;
        PRINT 'Dropped Property.Production_ID column.'
    END
END
GO

-- STEP 4: Migrate Staff table

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Staff' AND xtype='U')
BEGIN
    CREATE TABLE Staff (
        StaffType_ID   INT         PRIMARY KEY NOT NULL,
        StaffType_name VARCHAR(50),
        StaffType_Fee  VARCHAR(50)
    );
    PRINT 'Created Staff table (fresh).'
END
ELSE
BEGIN
    IF EXISTS (
        SELECT * FROM INFORMATION_SCHEMA.COLUMNS
        WHERE TABLE_NAME='Staff' AND COLUMN_NAME='Production_ID'
    )
    BEGIN
        DECLARE @fk_staff NVARCHAR(200)
        SELECT @fk_staff = CONSTRAINT_NAME
        FROM INFORMATION_SCHEMA.KEY_COLUMN_USAGE
        WHERE TABLE_NAME='Staff' AND COLUMN_NAME='Production_ID'
        IF @fk_staff IS NOT NULL
            EXEC('ALTER TABLE Staff DROP CONSTRAINT ' + @fk_staff)
        ALTER TABLE Staff DROP COLUMN Production_ID;
        PRINT 'Dropped Staff.Production_ID column.'
    END
END
GO

-- STEP 5: Junction tables (many-to-many)

-- Production <-> Location
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Production_Location' AND xtype='U')
BEGIN
    CREATE TABLE Production_Location (
        Production_ID INT NOT NULL FOREIGN KEY REFERENCES Production(Production_ID),
        Location_ID   INT NOT NULL FOREIGN KEY REFERENCES Location(Location_ID),
        PRIMARY KEY (Production_ID, Location_ID)
    );
    PRINT 'Created Production_Location junction table.'
END
GO

-- Production_Location <-> Property
-- Tracks which properties are required at which location for which production
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Production_Location_Property' AND xtype='U')
BEGIN
    CREATE TABLE Production_Location_Property (
        Production_ID INT NOT NULL,
        Location_ID   INT NOT NULL,
        Property_ID   INT NOT NULL FOREIGN KEY REFERENCES Property(Property_ID),
        PRIMARY KEY (Production_ID, Location_ID, Property_ID),
        FOREIGN KEY (Production_ID, Location_ID)
            REFERENCES Production_Location(Production_ID, Location_ID)
    );
    PRINT 'Created Production_Location_Property junction table.'
END
GO

-- Production <-> Staff (with quantity)
IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Production_Staff' AND xtype='U')
BEGIN
    CREATE TABLE Production_Staff (
        Production_ID INT NOT NULL FOREIGN KEY REFERENCES Production(Production_ID),
        StaffType_ID  INT NOT NULL FOREIGN KEY REFERENCES Staff(StaffType_ID),
        Quantity      INT NOT NULL DEFAULT 1,
        PRIMARY KEY (Production_ID, StaffType_ID)
    );
    PRINT 'Created Production_Staff junction table.'
END
GO

-- STEP 6: Login database setup

USE LoginDB;
GO

IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='Users' AND xtype='U')
BEGIN
    CREATE TABLE Users (
        Username VARCHAR(50)  PRIMARY KEY NOT NULL,
        Password VARCHAR(100) NOT NULL,
        Role     VARCHAR(20)  NOT NULL DEFAULT 'User'
    );
    PRINT 'Created Users table.'
END
GO

-- Default accounts (change passwords after setup)
IF NOT EXISTS (SELECT * FROM Users WHERE Username='admin')
    INSERT INTO Users (Username, Password, Role) VALUES ('admin', 'Admin@123', 'Admin');
IF NOT EXISTS (SELECT * FROM Users WHERE Username='viewer')
    INSERT INTO Users (Username, Password, Role) VALUES ('viewer', 'View@123', 'User');
GO

PRINT '=============================='
PRINT 'Database setup complete.'
PRINT 'Default accounts:'
PRINT '  admin  / Admin@123  (Admin)'
PRINT '  viewer / View@123   (User)'
PRINT 'Change these passwords after first login.'
PRINT '=============================='
