-- =====================================================================
-- BraemerLegacy  -  Shipbroking CRM
-- Database schema v4.7
--
-- Production runs on SQL Server 2012 (see db/sqlserver/README.txt).
-- This SQLite port is what developers run locally. Keep both in sync!
--
-- CHANGE LOG
--   2009-05-11  DM   initial schema (companies, vessels, fixtures)
--   2011-02-03  DM   added tblEnquiry / tblOffer (replaces "Deal Sheet" Excel)
--   2013-08-19  SK   commission invoicing + broker splits
--   2015-04-27  SK   tblActivity (calls/emails/market notes)
--   2017-10-02  AP   KYC fields on tblCompany (compliance project CMP-88)
--   2019-06-14  AP   triggers for fixture lifecycle (ticket FD-1311)
--   2022-01-10  ??   tblFxRate for multi-currency commissions
-- =====================================================================

PRAGMA foreign_keys = ON;

CREATE TABLE IF NOT EXISTS tblOffice (
    OfficeID        INTEGER PRIMARY KEY AUTOINCREMENT,
    OfficeCode      VARCHAR(5)   NOT NULL UNIQUE,      -- LON, SIN, HOU ...
    OfficeName      VARCHAR(100) NOT NULL,
    TimeZone        VARCHAR(50)  NULL,
    BaseCurrency    CHAR(3)      NOT NULL DEFAULT 'USD'
);

-- Roles are stored as a CSV string ('Broker,DeskHead'). Desk is free text
-- but the UI only offers: DRY, TANKER, GAS, CONTAINER, SNP.
CREATE TABLE IF NOT EXISTS tblUser (
    UserID          INTEGER PRIMARY KEY AUTOINCREMENT,
    UserName        VARCHAR(50)  NOT NULL UNIQUE,
    PasswordHash    VARCHAR(64)  NOT NULL,             -- unsalted SHA1, see FD-990
    FullName        VARCHAR(100) NOT NULL,
    Initials        VARCHAR(5)   NOT NULL,
    Email           VARCHAR(150) NULL,
    OfficeID        INTEGER      NULL REFERENCES tblOffice(OfficeID),
    Desk            VARCHAR(20)  NULL,
    Roles           VARCHAR(200) NOT NULL DEFAULT 'Broker',
    IsActive        BIT          NOT NULL DEFAULT 1,
    LastLoginDate   DATETIME     NULL,
    CreatedDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- CompanyType is a CSV of: OWNER, CHARTERER, TRADER, OPERATOR, AGENT
-- KYCStatus: PENDING, APPROVED, EXPIRED, REJECTED
CREATE TABLE IF NOT EXISTS tblCompany (
    CompanyID       INTEGER PRIMARY KEY AUTOINCREMENT,
    CompanyName     VARCHAR(200) NOT NULL,
    ShortName       VARCHAR(30)  NULL,
    CompanyType     VARCHAR(100) NOT NULL,
    Country         VARCHAR(60)  NULL,
    City            VARCHAR(60)  NULL,
    Address         VARCHAR(500) NULL,
    Website         VARCHAR(200) NULL,
    CreditRating    VARCHAR(5)   NULL,                 -- internal A/B/C/D
    KYCStatus       VARCHAR(20)  NOT NULL DEFAULT 'PENDING',
    KYCExpiryDate   DATETIME     NULL,
    AccountManagerUserID INTEGER NULL REFERENCES tblUser(UserID),
    Notes           TEXT         NULL,
    IsActive        BIT          NOT NULL DEFAULT 1,
    CreatedBy       VARCHAR(50)  NOT NULL,
    CreatedDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy      VARCHAR(50)  NULL,
    ModifiedDate    DATETIME     NULL
);

CREATE TABLE IF NOT EXISTS tblContact (
    ContactID       INTEGER PRIMARY KEY AUTOINCREMENT,
    CompanyID       INTEGER      NOT NULL REFERENCES tblCompany(CompanyID),
    FirstName       VARCHAR(60)  NOT NULL,
    LastName        VARCHAR(60)  NOT NULL,
    JobTitle        VARCHAR(100) NULL,
    Email           VARCHAR(150) NULL,
    Phone           VARCHAR(40)  NULL,
    Mobile          VARCHAR(40)  NULL,
    IsPrimary       BIT          NOT NULL DEFAULT 0,
    IsActive        BIT          NOT NULL DEFAULT 1,
    CreatedDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

-- Segment: DRY, TANKER, GAS, CONTAINER
CREATE TABLE IF NOT EXISTS tblVesselType (
    VesselTypeID    INTEGER PRIMARY KEY AUTOINCREMENT,
    TypeCode        VARCHAR(10)  NOT NULL UNIQUE,
    TypeName        VARCHAR(60)  NOT NULL,
    Segment         VARCHAR(20)  NOT NULL,
    MinDWT          INTEGER      NULL,
    MaxDWT          INTEGER      NULL
);

CREATE TABLE IF NOT EXISTS tblPort (
    PortID          INTEGER PRIMARY KEY AUTOINCREMENT,
    UNLocode        CHAR(5)      NOT NULL UNIQUE,
    PortName        VARCHAR(100) NOT NULL,
    Country         VARCHAR(60)  NOT NULL,
    Region          VARCHAR(30)  NOT NULL                -- e.g. USG, ECSA, WAF, AG, FEAST, CONT, MED
);

-- VesselStatus: OPEN, FIXED, ON_SUBS, DRYDOCK, UNKNOWN
CREATE TABLE IF NOT EXISTS tblVessel (
    VesselID        INTEGER PRIMARY KEY AUTOINCREMENT,
    IMONumber       CHAR(7)      NOT NULL UNIQUE,
    VesselName      VARCHAR(100) NOT NULL,
    VesselTypeID    INTEGER      NOT NULL REFERENCES tblVesselType(VesselTypeID),
    DWT             INTEGER      NOT NULL,
    YearBuilt       INTEGER      NULL,
    Flag            VARCHAR(40)  NULL,
    OwnerCompanyID  INTEGER      NULL REFERENCES tblCompany(CompanyID),
    OpenPortID      INTEGER      NULL REFERENCES tblPort(PortID),
    OpenDate        DATETIME     NULL,
    VesselStatus    VARCHAR(20)  NOT NULL DEFAULT 'UNKNOWN',
    LastPositionUpdate DATETIME  NULL,
    Remarks         VARCHAR(500) NULL
);

-- CharterType: VOY (voyage), TC (time charter), COA (contract of affreightment)
-- StatusID (see Constants.cs):
--   1 = Open, 2 = Working, 3 = On Subs, 4 = Fixed, 5 = Failed, 6 = Withdrawn
CREATE TABLE IF NOT EXISTS tblEnquiry (
    EnquiryID       INTEGER PRIMARY KEY AUTOINCREMENT,
    EnquiryRef      VARCHAR(20)  NOT NULL UNIQUE,      -- ENQ-2026-0042
    ChartererCompanyID INTEGER   NOT NULL REFERENCES tblCompany(CompanyID),
    ContactID       INTEGER      NULL REFERENCES tblContact(ContactID),
    CharterType     VARCHAR(5)   NOT NULL,
    VesselTypeID    INTEGER      NULL REFERENCES tblVesselType(VesselTypeID),
    Cargo           VARCHAR(100) NULL,
    Quantity        INTEGER      NULL,                 -- metric tonnes (VOY/COA)
    QuantityTolerancePct INTEGER NULL,                 -- e.g. 10 = 10% MOLOO
    DurationDays    INTEGER      NULL,                 -- TC only
    LoadPortID      INTEGER      NULL REFERENCES tblPort(PortID),
    DischargePortID INTEGER      NULL REFERENCES tblPort(PortID),
    LaycanFrom      DATETIME     NULL,
    LaycanTo        DATETIME     NULL,
    TargetRate      DECIMAL(12,2) NULL,
    RateBasis       VARCHAR(10)  NULL,                 -- PMT, PDPR, LUMPSUM, WS
    StatusID        INTEGER      NOT NULL DEFAULT 1,
    BrokerUserID    INTEGER      NOT NULL REFERENCES tblUser(UserID),
    Desk            VARCHAR(20)  NULL,
    Remarks         TEXT         NULL,
    CreatedBy       VARCHAR(50)  NOT NULL,
    CreatedDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy      VARCHAR(50)  NULL,
    ModifiedDate    DATETIME     NULL
);

-- OfferType: INDICATION, FIRM, COUNTER
-- OfferStatus: LIVE, EXPIRED, DECLINED, ACCEPTED
CREATE TABLE IF NOT EXISTS tblOffer (
    OfferID         INTEGER PRIMARY KEY AUTOINCREMENT,
    EnquiryID       INTEGER      NOT NULL REFERENCES tblEnquiry(EnquiryID),
    VesselID        INTEGER      NOT NULL REFERENCES tblVessel(VesselID),
    OwnerCompanyID  INTEGER      NOT NULL REFERENCES tblCompany(CompanyID),
    OfferType       VARCHAR(15)  NOT NULL,
    FreightRate     DECIMAL(12,2) NOT NULL,
    RateBasis       VARCHAR(10)  NOT NULL,
    DemurrageRate   DECIMAL(12,2) NULL,                 -- USD per day
    AddressCommPct  DECIMAL(5,2) NOT NULL DEFAULT 3.75,
    BrokeragePct    DECIMAL(5,2) NOT NULL DEFAULT 1.25,
    OfferStatus     VARCHAR(15)  NOT NULL DEFAULT 'LIVE',
    OfferedDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ExpiryDate      DATETIME     NULL,
    Remarks         VARCHAR(1000) NULL,
    CreatedBy       VARCHAR(50)  NOT NULL
);

-- FixtureStatus: 1 = On Subs, 2 = Fixed (clean), 3 = Failed, 4 = Completed
CREATE TABLE IF NOT EXISTS tblFixture (
    FixtureID       INTEGER PRIMARY KEY AUTOINCREMENT,
    FixtureRef      VARCHAR(20)  NOT NULL UNIQUE,      -- FX-2026-0108
    EnquiryID       INTEGER      NULL REFERENCES tblEnquiry(EnquiryID),
    OfferID         INTEGER      NULL REFERENCES tblOffer(OfferID),
    VesselID        INTEGER      NOT NULL REFERENCES tblVessel(VesselID),
    OwnerCompanyID  INTEGER      NOT NULL REFERENCES tblCompany(CompanyID),
    ChartererCompanyID INTEGER   NOT NULL REFERENCES tblCompany(CompanyID),
    CharterType     VARCHAR(5)   NOT NULL,
    CPForm          VARCHAR(30)  NULL,                 -- GENCON 94, NYPE 2015, ASBATANKVOY ...
    CPDate          DATETIME     NOT NULL,
    Cargo           VARCHAR(100) NULL,
    Quantity        INTEGER      NULL,
    DurationDays    INTEGER      NULL,
    LoadPortID      INTEGER      NULL REFERENCES tblPort(PortID),
    DischargePortID INTEGER      NULL REFERENCES tblPort(PortID),
    LaycanFrom      DATETIME     NULL,
    LaycanTo        DATETIME     NULL,
    FreightRate     DECIMAL(12,2) NOT NULL,
    RateBasis       VARCHAR(10)  NOT NULL,
    GrossFreightUSD DECIMAL(14,2) NULL,                -- calculated by FixtureController (!)
    AddressCommPct  DECIMAL(5,2) NOT NULL,
    BrokeragePct    DECIMAL(5,2) NOT NULL,
    StatusID        INTEGER      NOT NULL DEFAULT 1,
    SubsDueDate     DATETIME     NULL,
    SubsLiftedDate  DATETIME     NULL,
    BrokerUserID    INTEGER      NOT NULL REFERENCES tblUser(UserID),
    Remarks         TEXT         NULL,
    CreatedBy       VARCHAR(50)  NOT NULL,
    CreatedDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    ModifiedBy      VARCHAR(50)  NULL,
    ModifiedDate    DATETIME     NULL
);

-- Commission invoices raised to the owner (who pays brokerage).
-- InvoiceStatus: RAISED, PAID, OVERDUE, WRITTEN_OFF, CANCELLED
CREATE TABLE IF NOT EXISTS tblCommission (
    CommissionID    INTEGER PRIMARY KEY AUTOINCREMENT,
    FixtureID       INTEGER      NOT NULL REFERENCES tblFixture(FixtureID),
    InvoiceNo       VARCHAR(20)  NULL UNIQUE,
    PayerCompanyID  INTEGER      NOT NULL REFERENCES tblCompany(CompanyID),
    Currency        CHAR(3)      NOT NULL DEFAULT 'USD',
    Amount          DECIMAL(14,2) NOT NULL,
    InvoiceDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
    DueDate         DATETIME     NULL,
    PaidDate        DATETIME     NULL,
    InvoiceStatus   VARCHAR(15)  NOT NULL DEFAULT 'RAISED'
);

-- How a commission is split between brokers (must total 100 -- not enforced).
CREATE TABLE IF NOT EXISTS tblCommissionSplit (
    CommissionSplitID INTEGER PRIMARY KEY AUTOINCREMENT,
    CommissionID    INTEGER      NOT NULL REFERENCES tblCommission(CommissionID),
    UserID          INTEGER      NOT NULL REFERENCES tblUser(UserID),
    SplitPct        DECIMAL(5,2) NOT NULL
);

-- ActivityType: CALL, EMAIL, MEETING, NOTE, MARKET
CREATE TABLE IF NOT EXISTS tblActivity (
    ActivityID      INTEGER PRIMARY KEY AUTOINCREMENT,
    ActivityType    VARCHAR(10)  NOT NULL,
    CompanyID       INTEGER      NULL REFERENCES tblCompany(CompanyID),
    ContactID       INTEGER      NULL REFERENCES tblContact(ContactID),
    EnquiryID       INTEGER      NULL REFERENCES tblEnquiry(EnquiryID),
    FixtureID       INTEGER      NULL REFERENCES tblFixture(FixtureID),
    Subject         VARCHAR(200) NOT NULL,
    Notes           TEXT         NULL,
    UserID          INTEGER      NOT NULL REFERENCES tblUser(UserID),
    ActivityDate    DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS tblFxRate (
    Currency        CHAR(3)      NOT NULL,
    RateToUSD       DECIMAL(12,6) NOT NULL,
    AsOfDate        DATETIME     NOT NULL,
    PRIMARY KEY (Currency, AsOfDate)
);

CREATE TABLE IF NOT EXISTS tblAuditLog (
    AuditID         INTEGER PRIMARY KEY AUTOINCREMENT,
    TableName       VARCHAR(50)  NOT NULL,
    RecordID        INTEGER      NOT NULL,
    Action          VARCHAR(20)  NOT NULL,
    OldValue        TEXT         NULL,
    NewValue        TEXT         NULL,
    ChangedBy       VARCHAR(50)  NULL,
    ChangedDate     DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP
);

CREATE TABLE IF NOT EXISTS tblSystemSetting (
    SettingKey      VARCHAR(100) PRIMARY KEY,
    SettingValue    VARCHAR(500) NULL
);

CREATE INDEX IF NOT EXISTS IX_tblVessel_Open      ON tblVessel(VesselTypeID, OpenDate);
CREATE INDEX IF NOT EXISTS IX_tblEnquiry_Status   ON tblEnquiry(StatusID, BrokerUserID);
CREATE INDEX IF NOT EXISTS IX_tblFixture_CPDate   ON tblFixture(CPDate);
CREATE INDEX IF NOT EXISTS IX_tblActivity_Company ON tblActivity(CompanyID, ActivityDate);

-- ---------------------------------------------------------------------
-- TRIGGERS  (fixture lifecycle rules live here -- FD-1311)
-- ---------------------------------------------------------------------

CREATE TRIGGER IF NOT EXISTS trg_tblEnquiry_StatusAudit
AFTER UPDATE OF StatusID ON tblEnquiry
WHEN OLD.StatusID <> NEW.StatusID
BEGIN
    INSERT INTO tblAuditLog (TableName, RecordID, Action, OldValue, NewValue, ChangedBy)
    VALUES ('tblEnquiry', NEW.EnquiryID, 'STATUS', OLD.StatusID, NEW.StatusID, NEW.ModifiedBy);
END;

CREATE TRIGGER IF NOT EXISTS trg_tblFixture_StatusAudit
AFTER UPDATE OF StatusID ON tblFixture
WHEN OLD.StatusID <> NEW.StatusID
BEGIN
    INSERT INTO tblAuditLog (TableName, RecordID, Action, OldValue, NewValue, ChangedBy)
    VALUES ('tblFixture', NEW.FixtureID, 'STATUS', OLD.StatusID, NEW.StatusID, NEW.ModifiedBy);
END;

-- New fixture on subs: enquiry -> On Subs, vessel -> ON_SUBS.
CREATE TRIGGER IF NOT EXISTS trg_tblFixture_OnInsert
AFTER INSERT ON tblFixture
WHEN NEW.StatusID = 1
BEGIN
    UPDATE tblEnquiry SET StatusID = 3, ModifiedBy = NEW.CreatedBy, ModifiedDate = CURRENT_TIMESTAMP
     WHERE EnquiryID = NEW.EnquiryID;
    UPDATE tblVessel SET VesselStatus = 'ON_SUBS' WHERE VesselID = NEW.VesselID;
END;

-- Subs lifted ("fixed clean"):
--   * enquiry -> Fixed
--   * vessel  -> FIXED, open date rolled forward
--   * commission invoice raised to the owner = GrossFreight * BrokeragePct
--   * 100% split to the fixing broker (desk heads re-split manually)
CREATE TRIGGER IF NOT EXISTS trg_tblFixture_OnFixed
AFTER UPDATE OF StatusID ON tblFixture
WHEN NEW.StatusID = 2 AND OLD.StatusID = 1
BEGIN
    UPDATE tblEnquiry SET StatusID = 4, ModifiedBy = NEW.ModifiedBy, ModifiedDate = CURRENT_TIMESTAMP
     WHERE EnquiryID = NEW.EnquiryID;

    UPDATE tblVessel
       SET VesselStatus = 'FIXED',
           OpenPortID   = COALESCE(NEW.DischargePortID, OpenPortID),
           OpenDate     = date(COALESCE(NEW.LaycanTo, NEW.CPDate), '+' || COALESCE(NEW.DurationDays, 25) || ' days')
     WHERE VesselID = NEW.VesselID;

    INSERT INTO tblCommission (FixtureID, PayerCompanyID, Currency, Amount, InvoiceDate, DueDate, InvoiceStatus)
    VALUES (NEW.FixtureID, NEW.OwnerCompanyID, 'USD',
            ROUND(COALESCE(NEW.GrossFreightUSD, 0) * NEW.BrokeragePct / 100.0, 2),
            date('now'), date('now', '+30 days'), 'RAISED');

    UPDATE tblCommission
       SET InvoiceNo = 'INV-' || strftime('%Y', 'now') || '-' || substr('00000' || CommissionID, -5)
     WHERE CommissionID = last_insert_rowid();

    INSERT INTO tblCommissionSplit (CommissionID, UserID, SplitPct)
    VALUES (last_insert_rowid(), NEW.BrokerUserID, 100);
END;

-- Subs failed: enquiry back to Working, vessel back to OPEN, offer declined.
CREATE TRIGGER IF NOT EXISTS trg_tblFixture_OnFailed
AFTER UPDATE OF StatusID ON tblFixture
WHEN NEW.StatusID = 3 AND OLD.StatusID = 1
BEGIN
    UPDATE tblEnquiry SET StatusID = 2, ModifiedBy = NEW.ModifiedBy, ModifiedDate = CURRENT_TIMESTAMP
     WHERE EnquiryID = NEW.EnquiryID;
    UPDATE tblVessel SET VesselStatus = 'OPEN' WHERE VesselID = NEW.VesselID;
    UPDATE tblOffer  SET OfferStatus = 'DECLINED' WHERE OfferID = NEW.OfferID;
END;
