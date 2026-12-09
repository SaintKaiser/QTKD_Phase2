# Kiến trúc hệ thống QTKD (Tuần 05 — Nền tảng)

## 1. Sơ đồ thành phần Solution

Solution `QTKD.slnx` tổ chức project `QTKD.Api` theo 4 tầng logic. [API Tuần 06](week-06-api.md) mở rộng các tầng sẵn có để xử lý Customer, Contract và Pricing.

```mermaid
flowchart TB
    Client["Swagger / Postman / Client"] --> Controllers
    subgraph QTKD_Api["src/QTKD.Api"]
        Controllers["API Layer\n(CustomersController, ContractsController, PriceListsController)"]
        Application["Application Layer\n(CustomerService, ContractService, PricingService, DTOs)"]
        Domain["Domain Layer\n(Entities & Enums: Customer, Contract, PriceList, PriceItem)"]
        Infrastructure["Infrastructure Layer\n(QtkdDbContext, Migrations, DbInitializer)"]
        Controllers --> Application
        Application --> Domain
        Application --> Infrastructure
        Infrastructure --> Domain
    end
    Infrastructure --> Postgres[("PostgreSQL\n(qtkd_db)")]
```

## 2. Mô hình dữ liệu cốt lõi (ER Diagram)

```mermaid
erDiagram
    CUSTOMERS ||--o{ CONTRACTS : "has"
    CUSTOMERS ||--o{ PRICE_LISTS : "optional"
    CONTRACTS ||--o{ PRICE_LISTS : "optional"
    PRICE_LISTS ||--o{ PRICE_ITEMS : "contains"

    CUSTOMERS {
        int Id PK
        string CustomerCode UK
        string Name
        string TaxCode
        string Address
        string Representative
        string ContactInfo
        string Status
    }

    CONTRACTS {
        int Id PK
        string ContractNo UK
        int CustomerId FK
        string Title
        datetime StartDate
        datetime EndDate
        decimal ContractValue
        string PaymentTerms
        string ServiceTerms
        string AttachmentUrl
        string Status
    }

    PRICE_LISTS {
        int Id PK
        string Code UK
        string Name
        int CustomerId FK
        int ContractId FK
        string ServiceGroup
        datetime EffectiveDate
        datetime ExpiryDate
        int Version
        string Status
    }

    PRICE_ITEMS {
        int Id PK
        int PriceListId FK
        string ServiceCode
        string ServiceName
        string Unit
        decimal UnitPrice
        string Currency
    }
```

## 3. Đối chiếu thiết kế Phase 1 (QTKD_DATH)

- **Customer**: Đáp ứng mục 4.1 (`CustomerCode`, `Name`, `TaxCode`, `Address`, `Representative`, `ContactInfo`, `Status`).
- **Contract**: Đáp ứng mục 4.2 & 5.1 (`ContractNo`, `CustomerId`, `StartDate`, `EndDate`, `ContractValue`, `PaymentTerms`, `ServiceTerms`, `AttachmentUrl`, `Status`). Enum `ContractStatus` hỗ trợ các trạng thái `Draft`, `PendingApproval`, `UnderReview`, `Approved`, `Active`, `Rejected`, `RevisionRequested`, `Cancelled`, `Expired` để sẵn sàng cho luồng US03 và các quy tắc `CTR-01`, `CTR-02`, `CTR-03` ở Tuần 06.
- **PriceList & PriceItem**: Đáp ứng mục 4.4 & 5.2 (`Code`, `Name`, `EffectiveDate`, `ExpiryDate`, `Version`, `Status` và các chi tiết `ServiceCode`, `UnitPrice`).
