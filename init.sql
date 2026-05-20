-- ===========================================================================
-- MYSQL INITIALIZATION SCHEMA FOR AUTOPARTS WAREHOUSE
-- ===========================================================================

-- 1. Users Table
CREATE TABLE IF NOT EXISTS `Users` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `Username` VARCHAR(100) NOT NULL,
    `Email` VARCHAR(100) NOT NULL UNIQUE,
    `PasswordHash` TEXT NOT NULL,
    `Role` VARCHAR(50) NOT NULL
) ENGINE=InnoDB;

-- 2. Password Reset Tokens Table
CREATE TABLE IF NOT EXISTS `PasswordResetTokens` (
    `Id` INT AUTO_INCREMENT PRIMARY KEY,
    `UserId` INT NOT NULL,
    `Token` TEXT NOT NULL,
    `Expiration` DATETIME NOT NULL,
    CONSTRAINT `FK_PasswordResetTokens_Users` FOREIGN KEY (`UserId`) REFERENCES `Users` (`Id`) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 3. Products Table
CREATE TABLE IF NOT EXISTS `Products` (
    `ProductID` INT AUTO_INCREMENT PRIMARY KEY,
    `SKU` VARCHAR(50) NOT NULL UNIQUE,
    `Name` VARCHAR(200) NOT NULL,
    `Category` VARCHAR(50) NULL,
    `UnitPrice` DECIMAL(18,2) NOT NULL DEFAULT 0.00,
    `ReorderLevel` INT NOT NULL DEFAULT 10
) ENGINE=InnoDB;

-- 4. Warehouse Locations Table
CREATE TABLE IF NOT EXISTS `WarehouseLocations` (
    `LocationID` INT AUTO_INCREMENT PRIMARY KEY,
    `LocationCode` VARCHAR(20) NOT NULL UNIQUE,
    `Aisle` VARCHAR(10) NULL,
    `Shelf` VARCHAR(10) NULL,
    `Bin` VARCHAR(10) NULL
) ENGINE=InnoDB;

-- 5. Inventory Table
CREATE TABLE IF NOT EXISTS `Inventory` (
    `InventoryID` INT AUTO_INCREMENT PRIMARY KEY,
    `ProductID` INT NOT NULL,
    `LocationID` INT NOT NULL,
    `QuantityOnHand` INT NOT NULL DEFAULT 0,
    `LastUpdated` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    CONSTRAINT `FK_Inventory_Products` FOREIGN KEY (`ProductID`) REFERENCES `Products` (`ProductID`) ON DELETE CASCADE,
    CONSTRAINT `FK_Inventory_WarehouseLocations` FOREIGN KEY (`LocationID`) REFERENCES `WarehouseLocations` (`LocationID`) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 6. Customer Orders Table
CREATE TABLE IF NOT EXISTS `CustomerOrders` (
    `OrderID` INT AUTO_INCREMENT PRIMARY KEY,
    `OrderNumber` VARCHAR(50) NOT NULL UNIQUE,
    `CustomerName` VARCHAR(100) NULL,
    `OrderDate` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `Status` VARCHAR(30) NOT NULL DEFAULT 'New', -- New, Fulfilled, Shipped
    `TotalAmount` DECIMAL(18,2) NOT NULL DEFAULT 0.00
) ENGINE=InnoDB;

-- 7. Order Items Table
CREATE TABLE IF NOT EXISTS `OrderItems` (
    `OrderItemID` INT AUTO_INCREMENT PRIMARY KEY,
    `OrderID` INT NOT NULL,
    `ProductID` INT NOT NULL,
    `Quantity` INT NOT NULL,
    `UnitPrice` DECIMAL(18,2) NOT NULL,
    CONSTRAINT `FK_OrderItems_CustomerOrders` FOREIGN KEY (`OrderID`) REFERENCES `CustomerOrders` (`OrderID`) ON DELETE CASCADE,
    CONSTRAINT `FK_OrderItems_Products` FOREIGN KEY (`ProductID`) REFERENCES `Products` (`ProductID`) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- 8. Shipments Table
CREATE TABLE IF NOT EXISTS `Shipments` (
    `ShipmentID` INT AUTO_INCREMENT PRIMARY KEY,
    `OrderID` INT NOT NULL,
    `Carrier` VARCHAR(50) NULL,
    `TrackingNumber` VARCHAR(100) NULL,
    `ShippedDate` DATETIME NOT NULL,
    `Status` VARCHAR(20) NOT NULL DEFAULT 'Preparing', -- Preparing, InTransit, Delivered
    CONSTRAINT `FK_Shipments_CustomerOrders` FOREIGN KEY (`OrderID`) REFERENCES `CustomerOrders` (`OrderID`) ON DELETE CASCADE
) ENGINE=InnoDB;

-- 9. Notifications Table
CREATE TABLE IF NOT EXISTS `Notifications` (
    `NotificationID` INT AUTO_INCREMENT PRIMARY KEY,
    `RecipientRole` VARCHAR(50) NULL, -- e.g., Fulfillment Officer, Stock Clerk
    `Message` VARCHAR(500) NULL,
    `IsRead` BOOLEAN NOT NULL DEFAULT FALSE,
    `CreatedAt` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
) ENGINE=InnoDB;

-- 10. Purchase Orders Table
CREATE TABLE IF NOT EXISTS `PurchaseOrders` (
    `PONumber` INT AUTO_INCREMENT PRIMARY KEY,
    `VendorName` VARCHAR(100) NULL,
    `OrderDate` DATETIME NOT NULL,
    `Status` VARCHAR(20) NOT NULL DEFAULT 'Pending' -- Pending, Received
) ENGINE=InnoDB;

-- 11. PO Items Table
CREATE TABLE IF NOT EXISTS `POItems` (
    `POItemID` INT AUTO_INCREMENT PRIMARY KEY,
    `PONumber` INT NOT NULL,
    `ProductID` INT NOT NULL,
    `QuantityOrdered` INT NOT NULL,
    `QuantityReceived` INT NOT NULL DEFAULT 0,
    CONSTRAINT `FK_POItems_PurchaseOrders` FOREIGN KEY (`PONumber`) REFERENCES `PurchaseOrders` (`PONumber`) ON DELETE CASCADE,
    CONSTRAINT `FK_POItems_Products` FOREIGN KEY (`ProductID`) REFERENCES `Products` (`ProductID`) ON DELETE RESTRICT
) ENGINE=InnoDB;

-- 12. Pending Stocking Table
CREATE TABLE IF NOT EXISTS `PendingStocking` (
    `PendingID` INT AUTO_INCREMENT PRIMARY KEY,
    `SourceType` VARCHAR(20) NULL, -- Vendor, Return, Cancellation
    `ProductID` INT NOT NULL,
    `Quantity` INT NOT NULL,
    `LocationID` INT NULL,
    CONSTRAINT `FK_PendingStocking_Products` FOREIGN KEY (`ProductID`) REFERENCES `Products` (`ProductID`) ON DELETE CASCADE,
    CONSTRAINT `FK_PendingStocking_WarehouseLocations` FOREIGN KEY (`LocationID`) REFERENCES `WarehouseLocations` (`LocationID`) ON DELETE SET NULL
) ENGINE=InnoDB;

-- ===========================================================================
-- PERFORMANCE INDEXES
-- ===========================================================================
CREATE INDEX idx_users_email ON `Users`(`Email`);
CREATE INDEX idx_products_sku ON `Products`(`SKU`);
CREATE INDEX idx_locations_code ON `WarehouseLocations`(`LocationCode`);
CREATE INDEX idx_inventory_product ON `Inventory`(`ProductID`);
CREATE INDEX idx_inventory_location ON `Inventory`(`LocationID`);
CREATE INDEX idx_customer_orders_number ON `CustomerOrders`(`OrderNumber`);
CREATE INDEX idx_order_items_order ON `OrderItems`(`OrderID`);
CREATE INDEX idx_po_items_po ON `POItems`(`PONumber`);
