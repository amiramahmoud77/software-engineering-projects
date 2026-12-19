# Student Module Handoff

## Delivered in M0–M2

- .NET 10 MVC application with Identity authentication and Admin, Doctor, and Student roles.
- Locked EF Core schema with restrictive foreign keys, unique enrollment/attendance/grade constraints, and soft-delete filters.
- Admin workflows for Students, Doctors, Courses, and Enrollments.
- Doctor workflows for assigned courses and rosters, attendance recording/updating, and grade entry/updating.
- Service-layer ownership checks, `Result<T>`, `PagedList<T>`, shared validation messages, and integration/service tests.
- Milestone tags: `v0.3-platform`, `v0.5-admin`, and `v0.6-handoff`.

## Student Team Scope (M3)

Build the Student-facing experience: authenticated student profile and views for that student's courses, grades, and attendance. Enforce student ownership in service-layer queries and preserve the existing authorization behavior. No Student module implementation is included in this handoff.

## Shared Contracts

The Student team may consume:

- `ICurrentUserService` to identify the authenticated user.
- `PagedList<T>` for paginated results.
- `Result<T>` and `Result` for service outcomes.
- `ValidationMessages` for consistent user-facing validation and error text.

Existing Admin and Doctor services are not Student-facing service contracts. Define M3-specific services and viewmodels within the Student feature rather than passing entities to views or accessing the DbContext from controllers.

## Allowed Changes

- Add M3 code only under `Areas/Student`.
- Add focused tests for the Student area.

## Protected Areas

Do not modify `Program.cs`, entities/models, migrations, `Data/AppDbContext`, or existing Admin/Doctor controllers, services, viewmodels, and views. Do not change the locked database schema, shared authentication/authorization setup, or existing service contracts without explicit approval. Do not create Student-facing UI outside `Areas/Student`.
