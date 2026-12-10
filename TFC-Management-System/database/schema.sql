-- =====================================================================
-- TYRE FITMENT CENTRE (TFC) - DATABASE SCHEMA ONLY (SQL Server / Azure SQL)
-- Replaces the old data-only script. Creates all 24 tables + AuthUsers.
--
-- AZURE SQL / LOCAL: create an empty database, connect to it, then run this script.
-- This is a schema-only extract; verify it against the deployed database before use.
-- This file creates empty tables only. It does not insert sample or customer data.
-- Login accounts are NOT stored here; the app creates them on first start


-- ---------------------------------------------------------------------
-- 1. Lookup tables
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Cities        (City_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Cities PRIMARY KEY, City_Name VARCHAR(100) NULL);
CREATE TABLE dbo.Tyre_Brands   (TBID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tyre_Brands PRIMARY KEY, Tyre_Brand_Name VARCHAR(50) NULL);
CREATE TABLE dbo.Tyre_Sizes    (TSID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tyre_Sizes PRIMARY KEY, Tyre_Size_Desc VARCHAR(50) NULL);
CREATE TABLE dbo.Tyre_Types    (TTID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tyre_Types PRIMARY KEY, Tyre_Type_Name VARCHAR(50) NULL);
CREATE TABLE dbo.Vehicle_Makes (VMID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vehicle_Makes PRIMARY KEY, Vehicle_Make_Name VARCHAR(50) NULL);
CREATE TABLE dbo.Vehicle_Types (VTID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vehicle_Types PRIMARY KEY, Vehicle_Type_Name VARCHAR(50) NULL);
CREATE TABLE dbo.Statuses      (Status_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Statuses PRIMARY KEY, Status_Name VARCHAR(50) NULL, Status_Description VARCHAR(250) NULL);
CREATE TABLE dbo.Services      (Service_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Services PRIMARY KEY, Service_Name VARCHAR(100) NULL, Service_Description VARCHAR(200) NULL, Image_URL VARCHAR(500) NULL);

-- ---------------------------------------------------------------------
-- 2. Locations, persons, centres
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Locations (
  Location_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Locations PRIMARY KEY,
  City_ID INT NULL CONSTRAINT FK_Locations_Cities REFERENCES dbo.Cities(City_ID),
  Location_Name VARCHAR(50) NULL);

CREATE TABLE dbo.Persons (
  Person_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Persons PRIMARY KEY,
  First_Name VARCHAR(50) NULL, Last_Name VARCHAR(50) NULL,
  Email VARCHAR(100) NULL, Username VARCHAR(100) NULL, ID_No VARCHAR(13) NULL,
  Location_ID INT NULL CONSTRAINT FK_Persons_Locations REFERENCES dbo.Locations(Location_ID),
  Street VARCHAR(50) NULL);
-- Usernames are the login key, so they must be unique.
CREATE UNIQUE INDEX UX_Persons_Username ON dbo.Persons(Username) WHERE Username IS NOT NULL;

CREATE TABLE dbo.Tyre_Fitment_Centres (
  TFC_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tyre_Fitment_Centres PRIMARY KEY,
  Name VARCHAR(100) NULL, Email VARCHAR(100) NULL, Phone VARCHAR(100) NULL,
  Location_ID INT NULL CONSTRAINT FK_TFC_Locations REFERENCES dbo.Locations(Location_ID),
  Street VARCHAR(50) NULL);

-- ---------------------------------------------------------------------
-- 3. Role tables
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Managers (
  Manager_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Managers PRIMARY KEY,
  Person_ID INT NULL CONSTRAINT FK_Managers_Persons REFERENCES dbo.Persons(Person_ID),
  TFC_ID INT NULL CONSTRAINT FK_Managers_TFC REFERENCES dbo.Tyre_Fitment_Centres(TFC_ID));
CREATE TABLE dbo.ITAdmins (
  ITAdmin_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ITAdmins PRIMARY KEY,
  Person_ID INT NULL CONSTRAINT FK_ITAdmins_Persons REFERENCES dbo.Persons(Person_ID),
  TFC_ID INT NULL CONSTRAINT FK_ITAdmins_TFC REFERENCES dbo.Tyre_Fitment_Centres(TFC_ID));
CREATE TABLE dbo.Technicians (
  Technician_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Technicians PRIMARY KEY,
  Person_ID INT NULL CONSTRAINT FK_Technicians_Persons REFERENCES dbo.Persons(Person_ID),
  TFC_ID INT NULL CONSTRAINT FK_Technicians_TFC REFERENCES dbo.Tyre_Fitment_Centres(TFC_ID));
CREATE TABLE dbo.Customers (
  Customer_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,
  Person_ID INT NOT NULL CONSTRAINT FK_Customers_Persons REFERENCES dbo.Persons(Person_ID));
CREATE TABLE dbo.Customers_TyreFitmentCentres (
  CTID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Customers_TFC PRIMARY KEY,
  Customer_ID INT NULL CONSTRAINT FK_CustTFC_Customers REFERENCES dbo.Customers(Customer_ID),
  TFC_ID INT NULL CONSTRAINT FK_CustTFC_TFC REFERENCES dbo.Tyre_Fitment_Centres(TFC_ID),
  Loyalty_No VARCHAR(10) NULL);

-- ---------------------------------------------------------------------
-- 4. Vehicles and tyres
-- ---------------------------------------------------------------------
CREATE TABLE dbo.Vehicles (
  Vehicle_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Vehicles PRIMARY KEY,
  Customer_ID INT NULL CONSTRAINT FK_Vehicles_Customers REFERENCES dbo.Customers(Customer_ID),
  Registration_Number VARCHAR(20) NULL,
  Vehicle_Make_ID INT NULL CONSTRAINT FK_Vehicles_Makes REFERENCES dbo.Vehicle_Makes(VMID),
  Vehicle_Model VARCHAR(100) NULL,
  Vehicle_Type_ID INT NULL CONSTRAINT FK_Vehicles_Types REFERENCES dbo.Vehicle_Types(VTID),
  [Year] VARCHAR(4) NULL);

CREATE TABLE dbo.Tyres (
  Tyre_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tyres PRIMARY KEY,
  Tyre_Type_ID INT NULL CONSTRAINT FK_Tyres_Types REFERENCES dbo.Tyre_Types(TTID),
  Tyre_Brand_ID INT NULL CONSTRAINT DF_Tyres_Brand DEFAULT (41) CONSTRAINT FK_Tyres_Brands REFERENCES dbo.Tyre_Brands(TBID),
  Tyre_Size_ID INT NULL CONSTRAINT FK_Tyres_Sizes REFERENCES dbo.Tyre_Sizes(TSID),
  Customer_ID INT NULL CONSTRAINT FK_Tyres_Customers REFERENCES dbo.Customers(Customer_ID),
  Custom_Brand VARCHAR(50) NULL,
  [Status] VARCHAR(50) NULL CONSTRAINT DF_Tyres_Status DEFAULT ('Currently at Home'));

CREATE TABLE dbo.Vehicles_Tyres_Compatibilities (
  Compatibility_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Compat PRIMARY KEY,
  Vehicle_Type_ID INT NULL CONSTRAINT FK_Compat_VehicleTypes REFERENCES dbo.Vehicle_Types(VTID),
  Tyre_Type_ID INT NULL CONSTRAINT FK_Compat_TyreTypes REFERENCES dbo.Tyre_Types(TTID),
  Note VARCHAR(200) NULL);

-- ---------------------------------------------------------------------
-- 5. Services, stock, requests, tasks
-- ---------------------------------------------------------------------
CREATE TABLE dbo.TyreFitmentCentres_Services (
  TFCS_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TFCS PRIMARY KEY,
  TFC_ID INT NULL CONSTRAINT FK_TFCServices_TFC REFERENCES dbo.Tyre_Fitment_Centres(TFC_ID),
  Service_ID INT NULL CONSTRAINT FK_TFCServices_Services REFERENCES dbo.Services(Service_ID),
  Service_Price DECIMAL(10,2) NULL);

CREATE TABLE dbo.TyreFitmentCentres_Tyres (
  TTID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TFCTyres PRIMARY KEY,
  TFC_ID INT NULL CONSTRAINT FK_TFCTyres_TFC REFERENCES dbo.Tyre_Fitment_Centres(TFC_ID),
  Tyre_ID INT NULL CONSTRAINT FK_TFCTyres_Tyres REFERENCES dbo.Tyres(Tyre_ID),
  Stock_Quantity INT NULL,
  Unit_Price DECIMAL(10,2) NULL,
  Tyre_Status_ID INT NULL CONSTRAINT FK_TFCTyres_Status REFERENCES dbo.Statuses(Status_ID));

CREATE TABLE dbo.Technicians_Services (
  TSID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TechServices PRIMARY KEY,
  Technician_ID INT NULL CONSTRAINT FK_TechServices_Tech REFERENCES dbo.Technicians(Technician_ID),
  TFC_Service_ID INT NULL CONSTRAINT FK_TechServices_TFCS REFERENCES dbo.TyreFitmentCentres_Services(TFCS_ID));

CREATE TABLE dbo.Service_Requests (
  Request_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Requests PRIMARY KEY,
  TFC_Service_ID INT NULL CONSTRAINT FK_Requests_TFCS REFERENCES dbo.TyreFitmentCentres_Services(TFCS_ID),
  Request_Date DATETIME NULL CONSTRAINT DF_Requests_Date DEFAULT (GETDATE()),
  Status_ID INT NULL CONSTRAINT DF_Requests_Status DEFAULT (1) CONSTRAINT FK_Requests_Status REFERENCES dbo.Statuses(Status_ID),
  Total_Price DECIMAL(10,2) NULL,
  Note VARCHAR(200) NULL,
  Tyre_ID INT NULL CONSTRAINT FK_Requests_Tyres REFERENCES dbo.Tyres(Tyre_ID));

CREATE TABLE dbo.Tasks (
  Task_ID INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Tasks PRIMARY KEY,
  Request_ID INT NULL CONSTRAINT FK_Tasks_Requests REFERENCES dbo.Service_Requests(Request_ID),
  Tech_Service_ID INT NULL CONSTRAINT FK_Tasks_TechServices REFERENCES dbo.Technicians_Services(TSID),
  Start_Date DATETIME NULL, End_Date DATETIME NULL, Note VARCHAR(200) NULL);

-- Login accounts (the app fills this table on first start).
CREATE TABLE dbo.AuthUsers (
  Person_ID INT NOT NULL CONSTRAINT PK_AuthUsers PRIMARY KEY,
  PasswordHash VARCHAR(500) NOT NULL,
  [Role] VARCHAR(30) NOT NULL,
  IsActive BIT NOT NULL CONSTRAINT DF_AuthUsers_IsActive DEFAULT (1),
  CONSTRAINT FK_AuthUsers_Persons FOREIGN KEY (Person_ID) REFERENCES dbo.Persons(Person_ID) ON DELETE CASCADE);
GO

