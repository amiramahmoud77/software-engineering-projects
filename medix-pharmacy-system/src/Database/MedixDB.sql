-- MEDIX database: run once in SSMS. Login: admin / admin123
IF DB_ID('MedixDB') IS NULL CREATE DATABASE MedixDB;
GO
USE MedixDB;
GO
CREATE TABLE Roles(RoleID int IDENTITY PRIMARY KEY, RoleName nvarchar(50) NOT NULL UNIQUE, Description nvarchar(200));
CREATE TABLE Users(UserID int IDENTITY PRIMARY KEY, Username nvarchar(50) NOT NULL UNIQUE, PasswordHash nvarchar(128) NOT NULL,
  FullName nvarchar(100) NOT NULL, Email nvarchar(100), Phone nvarchar(20), RoleID int NOT NULL REFERENCES Roles(RoleID),
  IsActive bit NOT NULL DEFAULT 1, CreatedAt datetime NOT NULL DEFAULT GETDATE());
CREATE TABLE Categories(CategoryID int IDENTITY PRIMARY KEY, CategoryName nvarchar(100) NOT NULL, Description nvarchar(200));
CREATE TABLE Suppliers(SupplierID int IDENTITY PRIMARY KEY, SupplierName nvarchar(100) NOT NULL, Phone nvarchar(20), Email nvarchar(100), Address nvarchar(200));
CREATE TABLE Customers(CustomerID int IDENTITY PRIMARY KEY, CustomerName nvarchar(100) NOT NULL, Phone nvarchar(20), Address nvarchar(200));
CREATE TABLE Medicines(MedicineID int IDENTITY PRIMARY KEY, MedicineName nvarchar(100) NOT NULL, Barcode nvarchar(50) NOT NULL UNIQUE,
  CategoryID int NOT NULL REFERENCES Categories(CategoryID), Description nvarchar(300), PurchasePrice decimal(10,2) NOT NULL,
  SellingPrice decimal(10,2) NOT NULL, ReorderLevel int NOT NULL DEFAULT 10, IsActive bit NOT NULL DEFAULT 1);
CREATE TABLE Batches(BatchID int IDENTITY PRIMARY KEY, MedicineID int NOT NULL REFERENCES Medicines(MedicineID),
  BatchNumber nvarchar(50) NOT NULL, ExpiryDate date NOT NULL, Quantity int NOT NULL, PurchasePrice decimal(10,2) NOT NULL);
CREATE TABLE Purchases(PurchaseID int IDENTITY PRIMARY KEY, SupplierID int NOT NULL REFERENCES Suppliers(SupplierID),
  UserID int NOT NULL REFERENCES Users(UserID), PurchaseDate datetime NOT NULL DEFAULT GETDATE(), TotalAmount decimal(12,2) NOT NULL,
  PaymentStatus nvarchar(20) NOT NULL DEFAULT 'Paid');
CREATE TABLE PurchaseDetails(PurchaseDetailID int IDENTITY PRIMARY KEY, PurchaseID int NOT NULL REFERENCES Purchases(PurchaseID),
  BatchID int NOT NULL REFERENCES Batches(BatchID), Quantity int NOT NULL, UnitCost decimal(10,2) NOT NULL, Subtotal decimal(12,2) NOT NULL);
CREATE TABLE Sales(SaleID int IDENTITY PRIMARY KEY, CustomerID int NULL REFERENCES Customers(CustomerID),
  UserID int NOT NULL REFERENCES Users(UserID), SaleDate datetime NOT NULL DEFAULT GETDATE(), TotalAmount decimal(12,2) NOT NULL,
  Discount decimal(12,2) NOT NULL DEFAULT 0, NetAmount decimal(12,2) NOT NULL);
CREATE TABLE SaleDetails(SaleDetailID int IDENTITY PRIMARY KEY, SaleID int NOT NULL REFERENCES Sales(SaleID),
  BatchID int NOT NULL REFERENCES Batches(BatchID), Quantity int NOT NULL, UnitPrice decimal(10,2) NOT NULL, Subtotal decimal(12,2) NOT NULL);
CREATE TABLE Payments(PaymentID int IDENTITY PRIMARY KEY, SaleID int NOT NULL REFERENCES Sales(SaleID), Amount decimal(12,2) NOT NULL,
  PaymentMethod nvarchar(20) NOT NULL, PaymentDate datetime NOT NULL DEFAULT GETDATE());
CREATE TABLE Returns(ReturnID int IDENTITY PRIMARY KEY, SaleID int NOT NULL REFERENCES Sales(SaleID), UserID int NOT NULL REFERENCES Users(UserID),
  ReturnDate datetime NOT NULL DEFAULT GETDATE(), TotalAmount decimal(12,2) NOT NULL);
CREATE TABLE ReturnDetails(ReturnDetailID int IDENTITY PRIMARY KEY, ReturnID int NOT NULL REFERENCES Returns(ReturnID),
  BatchID int NOT NULL REFERENCES Batches(BatchID), Quantity int NOT NULL, UnitPrice decimal(10,2) NOT NULL, Subtotal decimal(12,2) NOT NULL);
GO
-- Default data
INSERT Roles(RoleName,Description) VALUES (N'Administrator',N'Full access'),(N'Pharmacist',N'Medicines, sales, purchases'),(N'Cashier',N'Sales only');
INSERT Users(Username,PasswordHash,FullName,Email,Phone,RoleID) VALUES
 (N'admin',CONVERT(nvarchar(64),HASHBYTES('SHA2_256',N'admin123'),2),N'Admin User',N'admin@medix.com',N'01000000000',1),
 (N'ahmed',CONVERT(nvarchar(64),HASHBYTES('SHA2_256',N'123456'),2),N'Ahmed Ali',N'ahmed@medix.com',N'01011111111',2),
 (N'mona',CONVERT(nvarchar(64),HASHBYTES('SHA2_256',N'123456'),2),N'Mona Hassan',N'mona@medix.com',N'01122222222',3);
INSERT Categories(CategoryName,Description) VALUES (N'Painkillers',N''),(N'Antibiotics',N''),(N'Vitamins',N''),(N'First Aid',N''),(N'Skin Care',N'');
INSERT Suppliers(SupplierName,Phone,Email,Address) VALUES (N'Global Pharma',N'01012345678',N'info@globalpharma.com',N'Cairo'),
 (N'United Medical',N'01123456789',N'info@united.com',N'Giza'),(N'Care Supplies',N'01234567890',N'info@care.com',N'Alexandria'),(N'Health Plus',N'01512345678',N'info@healthplus.com',N'Cairo');
INSERT Customers(CustomerName,Phone,Address) VALUES (N'Ahmed Mohamed',N'01012345678',N'Cairo'),(N'Sara Ali',N'01123456789',N'Giza'),
 (N'Omar Hassan',N'01234567890',N'Cairo'),(N'Mona Ibrahim',N'01567890123',N'Alexandria');
INSERT Medicines(MedicineName,Barcode,CategoryID,Description,PurchasePrice,SellingPrice,ReorderLevel) VALUES
 (N'Panadol Extra','6221000000011',1,N'Pain relief',35,60,20),(N'Vitamin C 1000mg','6221000000028',3,N'Supplement',50,85,15),
 (N'Augmentin 1g','6221000000035',2,N'Antibiotic',75,110,10),(N'Brufen 400mg','6221000000042',1,N'Pain relief',20,35,15),
 (N'Vitamin D','6221000000059',3,N'Supplement',40,70,10),(N'Cataflam','6221000000066',1,N'Pain relief',30,55,10);
INSERT Batches(MedicineID,BatchNumber,ExpiryDate,Quantity,PurchasePrice) VALUES
 (1,N'B-1001','2027-06-30',120,35),(2,N'B-1002','2027-09-30',40,50),(3,N'B-1003','2026-12-15',8,75),
 (4,N'B-1004','2026-12-20',65,20),(5,N'B-1005','2027-03-31',5,40),(6,N'B-1006','2027-01-31',3,30);
INSERT Purchases(SupplierID,UserID,PurchaseDate,TotalAmount,PaymentStatus) VALUES (1,1,GETDATE(),2200,N'Paid');
INSERT PurchaseDetails(PurchaseID,BatchID,Quantity,UnitCost,Subtotal) VALUES (1,1,20,35,700),(1,2,15,50,750),(1,3,10,75,750);
INSERT Sales(CustomerID,UserID,SaleDate,TotalAmount,Discount,NetAmount) VALUES (1,1,GETDATE(),315,0,315);
INSERT SaleDetails(SaleID,BatchID,Quantity,UnitPrice,Subtotal) VALUES (1,1,2,60,120),(1,2,1,85,85),(1,3,1,110,110);
INSERT Payments(SaleID,Amount,PaymentMethod) VALUES (1,315,N'Cash');
