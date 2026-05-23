# Quiet Attic Films — Production Management System

A Windows Forms database application built in C# (.NET Framework 4.7.2) with Microsoft SQL Server, developed as part of the BTEC HND in Computing — Unit 04: Database Design & Development.

## Overview

Quiet Attic Films is a London-based film production company specialising in short information films and advertisements for television. This system manages their productions, clients, locations, properties, and staff.

## Features

- **Client Management** — add, update, delete and search clients with email and phone validation
- **Production Management** — track productions linked to clients with type and duration
- **Location Management** — manage filming locations and assign them to productions
- **Property Management** — track props/equipment and assign them to specific locations per production
- **Staff Management** — manage staff types, fees, and assign them to productions
- **Role-based access** — Admin users can write data; Viewer users have read-only access
- **Search and filter** — live search across all forms
- **Row click to populate** — click any row in the grid to load it into the form for editing

## Database Structure

The system uses two SQL Server databases:

**QuietAttic** — main application database
- `Client` — client records
- `Production` — film productions linked to clients
- `Location` — filming locations
- `Property` — props and equipment
- `Staff` — staff type categories
- `Production_Location` — junction table (many-to-many)
- `Production_Location_Property` — junction table tracking which properties are at which location per production
- `Production_Staff` — junction table with quantity tracking

**LoginDB** — authentication database
- `Users` — username, password and role (Admin / User)

## Requirements

- Windows 10 or later
- Visual Studio 2019 or 2022
- .NET Framework 4.7.2
- SQL Server (any edition) or LocalDB
- SQL Server Management Studio (SSMS) to run the setup script

## Setup

### 1. Database

Open `DatabaseSetup.sql` in SSMS and run it. The script:
- Creates both databases (`QuietAttic` and `LoginDB`)
- Creates all tables including junction tables
- Migrates from any older schema automatically
- Seeds two default user accounts

Default login credentials:

| Username | Password  | Role  |
|----------|-----------|-------|
| admin    | Admin@123 | Admin |
| viewer   | View@123  | User  |

> **Change these passwords** after first login.

### 2. Connection string

Open `DatabaseConfig.cs` and update the `Server` constant to match your SQL Server instance:

```csharp
private const string Server = @"(LocalDB)\MSSQLLocalDB";  // change this
```

Common values:
- `(LocalDB)\MSSQLLocalDB` — LocalDB (default for Visual Studio)
- `localhost` — local default instance
- `DESKTOP-YOURPC\SQLEXPRESS` — SQL Server Express

To find your exact instance name, run this in SSMS:
```sql
SELECT @@SERVERNAME
```

### 3. Build and run

1. Open `WindowsFormsApp1.sln` in Visual Studio
2. Press `Ctrl+Shift+B` to build
3. Press `F5` to run

## Project Structure

```
QuietAtticFilms/
├── DatabaseSetup.sql              # Run this in SSMS to set up both databases
├── WindowsFormsApp1/
│   └── WindowsFormsApp1/
│       ├── DatabaseConfig.cs      # Change the server name here
│       ├── Client.cs / .Designer.cs
│       ├── Production.cs / .Designer.cs
│       ├── Location.cs / .Designer.cs
│       ├── Property.cs / .Designer.cs
│       ├── Staff.cs / .Designer.cs
│       ├── LoginForm.cs / .Designer.cs
│       ├── Home.cs / .Designer.cs
│       └── QuietAttic.cs          # Splash screen / entry point
```

## How to use

### Adding a record
Fill in all fields and click **Insert**.

### Updating a record
Click desired row in the grid — fields populate automatically

Then edit the fields and click **Update**.

### Deleting a record
Either:
- Type the ID in the ID field and click **Delete**
- Click a row in the grid then click **Delete**

A confirmation dialog will appear before anything is deleted.

### Searching
Type in the **Search** box above the grid. Results filter live as you type. You can search by ID, name, or any relevant field.

