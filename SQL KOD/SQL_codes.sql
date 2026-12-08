-- 1) BAĞIMSIZ TABLOLAR

CREATE TABLE CATEGORY (
    CategoryID    INT PRIMARY KEY,
    CategoryName  VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE MATERIAL (
    MaterialID    INT PRIMARY KEY,
    MaterialName  VARCHAR(100) NOT NULL UNIQUE
);


-- 2) ANA VERİ TABLOLARI

CREATE TABLE PERSON (
    PersonID      INT PRIMARY KEY,
    FirstName     VARCHAR(50)  NOT NULL,
    LastName      VARCHAR(50)  NOT NULL,
    Phone         VARCHAR(20),
    Email         VARCHAR(100) UNIQUE,
    Customer      BOOLEAN      NOT NULL DEFAULT FALSE,
    Employee      BOOLEAN      NOT NULL DEFAULT FALSE,
    CONSTRAINT chk_person_type CHECK (Customer = TRUE OR Employee = TRUE)
);

CREATE TABLE PERSONLOGIN (
    UserID        INT PRIMARY KEY,
    PersonID      INT NOT NULL UNIQUE,
    UserName      VARCHAR(50)  NOT NULL UNIQUE,
    PasswordHash  VARCHAR(255) NOT NULL,
    FOREIGN KEY (PersonID) REFERENCES PERSON(PersonID)
        ON UPDATE CASCADE
        ON DELETE CASCADE
);

CREATE TABLE PRODUCT (
    ProductID       INT PRIMARY KEY,
    ProductName     VARCHAR(150) NOT NULL,
    CategoryID      INT NOT NULL,
    UnitPrice       DECIMAL(10, 2) NOT NULL,
    StockQuantity   INT NOT NULL DEFAULT 0,
    FOREIGN KEY (CategoryID) REFERENCES CATEGORY(CategoryID)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);


-- 3) OVERLAP
CREATE TABLE CUSTOMER (
    PersonID INT PRIMARY KEY,
    Address  VARCHAR(255),
    FOREIGN KEY (PersonID) REFERENCES PERSON(PersonID)
        ON DELETE CASCADE
        ON UPDATE CASCADE
);

CREATE TABLE EMPLOYEE (
    PersonID  INT PRIMARY KEY,
    POSITION  VARCHAR(100) NOT NULL,
    FOREIGN KEY (PersonID) REFERENCES PERSON(PersonID)
        ON DELETE CASCADE
        ON UPDATE CASCADE
);

-- 4) TRANSACTION TABLOLARI

CREATE TABLE "ORDER" (
    OrderID      INT PRIMARY KEY,
    PersonID     INT NOT NULL,
    OrderDate    TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    TotalAmount  DECIMAL(10, 2) NOT NULL DEFAULT 0.00,
    FOREIGN KEY (PersonID) REFERENCES PERSON(PersonID)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

CREATE TABLE PAYMENT (
    PaymentID    INT PRIMARY KEY,
    OrderID      INT NOT NULL UNIQUE,
    Amount       DECIMAL(10, 2) NOT NULL,
    PaymentDate  TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY (OrderID) REFERENCES "ORDER"(OrderID)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

-- 5) N-N Tablosu

CREATE TABLE PRODUCTMATERIAL (
    ProductID   INT NOT NULL,
    MaterialID  INT NOT NULL,
    PRIMARY KEY (ProductID, MaterialID),
    FOREIGN KEY (ProductID) REFERENCES PRODUCT(ProductID)
        ON UPDATE CASCADE
        ON DELETE CASCADE,
    FOREIGN KEY (MaterialID) REFERENCES MATERIAL(MaterialID)
        ON UPDATE CASCADE
        ON DELETE RESTRICT
);

CREATE TABLE ORDERITEM (
    OrderItemID  INT PRIMARY KEY,
    OrderID      INT NOT NULL,
    ProductID    INT NOT NULL,
    Quantity     INT NOT NULL,
    UnitPrice    DECIMAL(10, 2) NOT NULL,
    FOREIGN KEY (OrderID) REFERENCES "ORDER"(OrderID)
        ON UPDATE CASCADE
        ON DELETE CASCADE,
    FOREIGN KEY (ProductID) REFERENCES PRODUCT(ProductID)
        ON UPDATE CASCADE
        ON DELETE RESTRICT,
    UNIQUE (OrderID, ProductID)
);

-- TRIGGERLAR VE FONKSİYONLAR

-- Telefona otomatik 0 ekle
CREATE OR REPLACE FUNCTION telefon_sifir_ekle()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.phone IS NOT NULL THEN
        IF LEFT(NEW.phone, 1) != '0' THEN
            NEW.phone = '0' || NEW.phone;
        END IF;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER telefon_duzenle
BEFORE INSERT OR UPDATE ON person
FOR EACH ROW
EXECUTE FUNCTION telefon_sifir_ekle();


-- Email kontrolü
CREATE OR REPLACE FUNCTION email_kontrol()
RETURNS TRIGGER AS $$
BEGIN
    IF NEW.email IS NOT NULL THEN
        IF NEW.email NOT LIKE '%@%' THEN
            RAISE EXCEPTION 'Email @ işareti içermeli';
        END IF;
        
        IF NEW.email NOT LIKE '%@%.%' THEN
            RAISE EXCEPTION 'Email formatı hatalı (ornek@mail.com)';
        END IF;
    END IF;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER email_kontrol_trigger
BEFORE INSERT OR UPDATE ON person
FOR EACH ROW
EXECUTE FUNCTION email_kontrol();


-- Sipariş verilince stoktan düş
CREATE OR REPLACE FUNCTION stok_azalt()
RETURNS TRIGGER AS $$
BEGIN
    UPDATE product
    SET stockquantity = stockquantity - NEW.quantity
    WHERE productid = NEW.productid;
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER stok_azalt_trigger
AFTER INSERT ON orderitem
FOR EACH ROW
EXECUTE FUNCTION stok_azalt();


-- Sipariş tutarını hesapla
CREATE OR REPLACE FUNCTION siparis_tutari_hesapla()
RETURNS TRIGGER AS $$
DECLARE
    tutar DECIMAL(10, 2);
BEGIN
    SELECT SUM(quantity * unitprice) INTO tutar
    FROM orderitem
    WHERE orderid = NEW.orderid;
    
    IF tutar IS NULL THEN
        tutar = 0;
    END IF;
    
    UPDATE "order"
    SET totalamount = tutar
    WHERE orderid = NEW.orderid;
    
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER siparis_tutar_guncelle
AFTER INSERT ON orderitem
FOR EACH ROW
EXECUTE FUNCTION siparis_tutari_hesapla();


-- Müşteri toplam harcama
CREATE OR REPLACE FUNCTION musteri_harcama(musteri_no INT)
RETURNS DECIMAL(10, 2) AS $$
DECLARE
    toplam_tutar DECIMAL(10, 2);
BEGIN
    SELECT SUM(totalamount) INTO toplam_tutar
    FROM "order"
    WHERE personid = musteri_no;
    
    IF toplam_tutar IS NULL THEN
        toplam_tutar = 0;
    END IF;
    
    RETURN toplam_tutar;
END;
$$ LANGUAGE plpgsql;


-- Stok yeterli mi kontrol
CREATE OR REPLACE FUNCTION stok_yeterli_mi()
RETURNS TRIGGER AS $$
DECLARE
    stok_durumu INT;
BEGIN
    SELECT stockquantity INTO stok_durumu
    FROM product
    WHERE productid = NEW.productid;
    
    IF stok_durumu < NEW.quantity THEN
        RAISE EXCEPTION 'Yeterli stok yok! Stok: %, İstenen: %', stok_durumu, NEW.quantity;
    END IF;
    
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER stok_kontrol
BEFORE INSERT ON orderitem
FOR EACH ROW
EXECUTE FUNCTION stok_yeterli_mi();


-- Çok satan ürünler
CREATE OR REPLACE FUNCTION cok_satanlar(adet INT DEFAULT 10)
RETURNS TABLE (
    urun_id INT,
    urun_adi VARCHAR(150),
    satis_adedi BIGINT,
    toplam_gelir DECIMAL(10, 2)
) AS $$
BEGIN
    RETURN QUERY
    SELECT 
        p.productid,
        p.productname,
        SUM(oi.quantity),
        SUM(oi.quantity * oi.unitprice)
    FROM product p
    JOIN orderitem oi ON p.productid = oi.productid
    GROUP BY p.productid, p.productname
    ORDER BY SUM(oi.quantity) DESC
    LIMIT adet;
END;
$$ LANGUAGE plpgsql;


-- Sipariş iptal stok iadesi
CREATE OR REPLACE FUNCTION siparis_iptal_stok_iade()
RETURNS TRIGGER AS $$
BEGIN
    UPDATE product
    SET stockquantity = stockquantity + OLD.quantity
    WHERE productid = OLD.productid;
    RETURN OLD;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER iptal_stok_iade
AFTER DELETE ON orderitem
FOR EACH ROW
EXECUTE FUNCTION siparis_iptal_stok_iade();


-- Ödeme kontrolü - sipariş ödenmiş mi
CREATE OR REPLACE FUNCTION odeme_yapildi_mi(siparis_id INT)
RETURNS BOOLEAN AS $$
DECLARE
    odeme_var BOOLEAN;
BEGIN
    SELECT EXISTS(
        SELECT 1 FROM payment WHERE orderid = siparis_id
    ) INTO odeme_var;
    
    RETURN odeme_var;
END;
$$ LANGUAGE plpgsql;

-- VERİ EKLEMELERİ

INSERT INTO CATEGORY (CategoryID, CategoryName) VALUES
(101, 'Earring'),
(102, 'Necklase'),
(103, 'Ring'),
(104, 'Watch');

INSERT INTO MATERIAL (MaterialID, MaterialName) VALUES
(501, 'Gold'),
(502, 'Silver'),
(503, 'Stainless Steel');

INSERT INTO PERSON (PersonID, FirstName, LastName, Phone, Email, Customer, Employee) VALUES
(1, 'Ali', 'Yılmaz', '05551234916', 'ali.yilmaz@example.com', TRUE, FALSE),
(2, 'Ayşe', 'Kara', '05555678216', 'ayse.kara@example.com', FALSE, TRUE),
(3, 'Mehmet', 'Demir', '05590121480', 'mehmet.demir@example.com', TRUE, TRUE);

INSERT INTO PERSONLOGIN (UserID, PersonID, UserName, PasswordHash) VALUES
(10, 1, 'aliyilmaz', 'hash123'),
(11, 3, 'mehmetdemir', 'hash456');

INSERT INTO CUSTOMER (PersonID, Address) VALUES
(1, 'Ankara Cad. No:10, İstanbul'),
(3, 'İzmir Sok. No:5, İzmir');

INSERT INTO EMPLOYEE (PersonID, POSITION) VALUES
(2, 'Shop Assistant'),
(3, 'Warehouse Manager');

INSERT INTO PRODUCT (ProductID, ProductName, CategoryID, UnitPrice, StockQuantity) VALUES
(201, 'Gold Watch', 104, 4500.00, 50),
(202, 'Stainless Steel Necklase', 102, 250.00, 200),
(203, 'Silver Ring', 103, 750.00, 75);

INSERT INTO PRODUCTMATERIAL (ProductID, MaterialID) VALUES
(201, 501),
(203, 502);

INSERT INTO "ORDER" (OrderID, PersonID, TotalAmount) VALUES
(1001, 1, 0.00);

INSERT INTO ORDERITEM (OrderItemID, OrderID, ProductID, Quantity, UnitPrice) VALUES
(3001, 1001, 201, 1, 4500.00);

INSERT INTO PAYMENT (PaymentID, OrderID, Amount, PaymentDate) VALUES
(4001, 1001, 4500.00, CURRENT_TIMESTAMP);

UPDATE EMPLOYEE
SET POSITION = 'Shop Manager'
WHERE PersonID = 2;