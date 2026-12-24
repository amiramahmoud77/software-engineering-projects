<p align="center"><img src="https://capsule-render.vercel.app/api?type=waving&color=0:14305C,100:00BF63&height=230&section=header&text=MEDIX&fontSize=75&fontColor=ffffff&animation=fadeIn" alt="MEDIX" width="100%"></p>

<p align="center"><img src="https://readme-typing-svg.demolab.com?font=Fira+Code&size=22&color=00BF63&center=true&vCenter=true&width=650&lines=Pharmacy+Management+System;Stock+%7C+Sales+%7C+Purchases+%7C+Reports;Light+and+Dark+themes" alt="Pharmacy Management System"></p>

<p align="center">
<img src="https://img.shields.io/badge/C%23-239120?style=for-the-badge" alt="C#">
<img src="https://img.shields.io/badge/WPF-.NET%208-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt="WPF">
<img src="https://img.shields.io/badge/SQL%20Server-CC2927?style=for-the-badge" alt="SQL Server">
</p>

<p align="center">
<a href="https://drive.google.com/file/d/1ZTh-fFJU4qZlySDjUTyFdtXpDZ_e0yRu/view"><img src="https://img.shields.io/badge/▶_Demo_Video-00BF63?style=for-the-badge" alt="Demo video"></a>
<a href="https://drive.google.com/file/d/1Hs30CmemfAVHIfP3xWvhqOhhKyGYcsbA/view"><img src="https://img.shields.io/badge/UI_Design-004AAD?style=for-the-badge" alt="UI design"></a>
<a href="docs/presentation.pdf"><img src="https://img.shields.io/badge/Presentation-14305C?style=for-the-badge" alt="Presentation"></a>
</p>

---

## 🎯 About

**MEDIX** is a desktop pharmacy management system.

| ❌ Problem | ✅ Solution |
|---|---|
| Managing stock and sales manually causes delays and inconsistent records | One system that checks availability, updates stock and generates reports |

## ✨ Features

| Module | What it does |
|:--|:--|
| 📊 **Dashboard** | Daily sales, low-stock and near-expiry alerts |
| 💊 **Medicines & Categories** | Catalog, pricing and batches |
| 📦 **Stock** | Expiry and low-stock tracking |
| 🧾 **Sales & Returns** | Checkout, printable invoices and returns |
| 🚚 **Purchases & Suppliers** | Purchases update stock automatically |
| 👥 **Customers & Payments** | Customer records and payments |
| 📈 **Reports** | CSV export |
| ⚙️ **Settings** | Users, permissions, backup and password |

## 👥 Roles

| Role | Access |
|---|---|
| 🛒 Cashier | Dashboard, medicines, stock, sales, returns, customers |
| 💊 Pharmacist | Cashier pages + categories, suppliers, purchases, payments, reports |
| 🛡️ Administrator | Everything, including users and settings |

## 📐 Diagrams

<details>
<summary><b>🌐 Context</b></summary>
<br>

![🌐 Context](docs/context-diagram.png)

</details>

<details>
<summary><b>🔄 DFD Level 1</b></summary>
<br>

![🔄 DFD Level 1](docs/dfd-level1.png)

</details>

<details>
<summary><b>🎭 Use Case</b></summary>
<br>

![🎭 Use Case](docs/use-case.png)

</details>

<details>
<summary><b>🔁 Sequence</b></summary>
<br>

![🔁 Sequence](docs/sequence.png)

</details>

<details>
<summary><b>⚡ Activity</b></summary>
<br>

![⚡ Activity](docs/activity.png)

</details>

<details>
<summary><b>🧩 Class</b></summary>
<br>

![🧩 Class](docs/class.png)

</details>

<details>
<summary><b>🗄️ Database ERD</b></summary>
<br>

![🗄️ Database ERD](docs/database-erd.jpg)

</details>

## 🚀 How to run

1. Open `src/Database/MedixDB.sql` in SSMS and click **Execute**.
2. Add a class `DbSettings.cs`:

```csharp
namespace Medix;

public static partial class Db
{
    public const string Conn = "Server=.;Database=MedixDB;Trusted_Connection=True;TrustServerCertificate=True";
}
```

3. Open `src/Medix.csproj` in Visual Studio and press **F5**.

## 👩‍💻 Team

| Name | Contribution |
|---|---|
| 🌟 Donia Khaled Samir | Idea, UI design, database, ERD, DFD, use case, implementation |
| 🌟 Ghalia Ahmed | Idea, requirements, other diagrams, implementation |
| 🌟 Omar Hassan | Implementation |
| 🌟 Ahmed Elsayed | Implementation |

## 📚 Documents

📄 [Project document](docs/project-document.pdf) · 📐 [All diagrams](docs/diagrams.pdf) · 🖥️ [Presentation](docs/presentation.pdf)

<p align="center"><img src="https://capsule-render.vercel.app/api?type=waving&color=0:14305C,100:00BF63&height=110&section=footer" alt="" width="100%"></p>
