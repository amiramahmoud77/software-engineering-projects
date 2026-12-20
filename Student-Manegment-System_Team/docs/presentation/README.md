# Student Management System Presentation

## Open the presentation

Open [SMS-Presentation.pptx](./SMS-Presentation.pptx) in PowerPoint or another compatible presentation app. Presenter names are included in each slide footer and speaker notes.

The PDF export was skipped because LibreOffice (`libreoffice` / `soffice`) is not installed in the current environment.

## Presenter mapping

| Slides | Presenter |
|---|---|
| 1-2, 15 | Reda Elsayed |
| 3, 5, 14 | Khaled Gamal |
| 4, 9, 12 | Mohamed Attwa |
| 6, 10-11 | Elshafeii Mohamed Elghreeb |
| 7-8, 13 | Hazem Ashraf |

## Run the live demo

From `Student-Manegment-System_Team/`:

```powershell
dotnet run --project src/Sms.Web --urls http://127.0.0.1:5188
```

Open <http://127.0.0.1:5188/Account/Login>. The local development seed accounts are:

| Role | Email | Password |
|---|---|---|
| Admin | `admin@sms.local` | `Admin@123` |
| Doctor | `doctor@sms.local` | `Doctor@123` |
| Student | `student@sms.local` | `Student@123` |

These are development-only credentials; do not use them in production.

## Screenshots

Real screenshots were captured from the running app with Playwright:

- `screenshots/01-login.png`
- `screenshots/02-admin-students.png` (search and pagination)
- `screenshots/03-admin-courses.png`
- `screenshots/04-admin-enrollments.png`
- `screenshots/05-doctor-courses.png`
- `screenshots/06-doctor-attendance.png`
- `screenshots/07-doctor-grades.png`
- `screenshots/08-doctor-grades-mobile.png` (390 x 844)

The presentation uses four of these screenshots on slide 11.

## Source files and ignore note

The Gantt chart and diagrams are extracted from `doc-1.pdf`; requirements and team assignments are from `doc-2.pdf`.

`pr.pdf` is the instructor guide. It remains local and is ignored by the repository rule `Student-Manegment-System_Team/pr.pdf`.
