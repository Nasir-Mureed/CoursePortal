# CoursePortal — Board Presentation Notes

**Project:** CoursePortal  
**Type:** Educational course portal (web application)  
**Audience:** Students, mentors, and platform administrators  
**Date:** December 2026

This document lists what CoursePortal does, how it is built, and the design strategy behind the platform. It is written so the project can be presented to a review board without walking through the source code.

---

## 1. What the project is

CoursePortal is a classroom website for a course-based learning environment.

A visitor can browse active courses. A student can register, request a seat, and join the class only after the owning mentor approves. Once enrolled, the student and mentor share a live class chat, a one-way announcement board, and a course mark sheet. Platform administrators oversee the whole site.

The product is intentionally narrow: it covers the academic loop of **request → approve → teach in the class workspace**.

---

## 2. Problem the platform solves

Without a shared portal, course enrollment and class communication often sit in separate tools. CoursePortal keeps those steps in one place:

- Students see which courses are open and can request a seat.
- Mentors stay in control of who enters their class.
- Enrolled members have a private class conversation.
- Mentors can publish official notices without mixing them into chat.
- Mentors enter course marks in three parts, and students can read their own mark sheet.
- Admins can see users, courses, enrollments, chats, announcements, and marks from one dashboard.

---

## 3. Who uses the system

| Role | How the account is created | What they can do |
|---|---|---|
| Student | Self-registration | Browse courses, request enrollment, open chat, announcements, and their mark sheet after approval |
| Mentor | Self-registration | Create and own courses, approve/reject requests, add students, run class chat and notices, enter marks |
| Admin | Seeded at startup, or granted later by an existing admin | Oversee the whole platform: users, mentors, students, courses, enrollments, chats, announcements, marks |
| Guest | No account | View the public home, about, and privacy pages |

After login or registration, each person is sent to the home page that matches their role.

Public registration allows **Student** or **Mentor** only. Admin accounts are not created through the public register form.

---

## 4. Features implemented

### 4.1 Public site

- Home page with live course catalog from the database
- About page describing the classroom model and technology stack
- Privacy page covering account, enrollment, chat, and announcement data
- Login and registration screens
- Role-based navigation after sign-in

### 4.2 Accounts and identity

- Email and password registration
- Login, logout, and remember-me
- Password rules: at least 6 characters and at least one digit
- Three Identity roles: Student, Mentor, Admin
- Student registration also creates a student profile row used for enrollments
- Default platform admin is created automatically on startup if it does not already exist
- The default admin email is reserved and cannot be registered by the public form

### 4.3 Student features

- Student dashboard with enrolled count, pending requests, and available courses
- Browse active courses that the student has not already requested or joined
- Send an enrollment **request** (status starts as Pending)
- See request status: Pending, Enrolled, or Rejected
- Re-request a course after a rejection
- Open class chat, class announcements, and the course mark sheet only after enrollment is approved
- See sectional marks out of 25, midterm out of 35, final term out of 40, and the total out of 100
- Pending students wait for mentor review; they cannot enter the class workspace

### 4.4 Mentor features

- Mentor dashboard with course count, student count, and pending requests
- Create a course (name, code, description, credits, duration, category, active/inactive)
- Each created course is owned by the creating mentor
- Manage only courses that mentor owns
- Approve or reject pending requests
- Add a registered student directly to the course
- Open the class chat
- Post class announcements
- Enter marks for each enrolled student: sectional / 25, midterm / 35, final / 40
- Review current enrollments and their statuses

### 4.5 Class workspace

Available to the owning mentor and enrolled students. Platform admins can also enter any class.

**Group chat**

- Live conversation for one course
- Messages are saved in the database, so history remains after refresh
- Sender name, role, and time are shown
- The signed-in user’s own messages appear on the opposite side of the thread
- Empty messages are rejected; messages are limited to 2,000 characters
- Only course members can join the chat group

**Announcements**

- One-way class notices
- Mentors (and admins) post a title and body
- Students can read notices; they cannot reply on the announcement board
- New announcements appear live for people already on the page
- Announcement history is stored with the course

**Mark sheet**

- Each course uses the same three-part marking scheme
- Sectional: 25 marks (25%)
- Midterm exam: 35 marks (35%)
- Final term exam: 40 marks (40%)
- Total: 100 marks
- Mentors and admins can enter or update marks for enrolled students
- A part can stay blank until that exam is marked
- The total appears only after all three parts are saved
- Students see only their own mark sheet for that course
- Marks stay with the enrollment, so each course keeps a separate record

### 4.6 Admin features

The admin area is a control panel for the whole portal:

- Dashboard counts: users, admins, mentors, students, courses, enrollments, pending requests, chat messages, announcements
- Course mark sheets, with the same sectional / midterm / final scheme
- Recent courses, enrollments, chat messages, and announcements
- User list with role visibility
- Grant admin access to another user
- Revoke admin access, with two safeguards: the default admin cannot be removed, and at least one admin must remain
- Mentor list and mentor detail (their courses and enrollments)
- Student list and student detail (their enrollments)
- Course list, create a course and assign a mentor, activate or deactivate a course
- Approve or reject requests, and add students, on any course
- Open any class chat
- View every class announcement on the platform
- Open any course mark sheet and enter or update marks
- Read chat transcripts from the course control page
- See stored marks on the course control page and on a student’s record

Only an existing admin can grant admin access.

### 4.7 Access rules

- Chat, announcements, and mark sheets are private to the course.
- A student can see only their own marks.
- A student must be **Enrolled** to enter. Pending or rejected students are blocked.
- A mentor can enter only courses they own.
- Another mentor cannot manage, chat in, or announce to a course they do not own.
- An admin can enter any course and moderate it.
- Enrollment is unique per student and course. A student cannot hold two rows for the same class.

---

## 5. Main user flows

### Student journey

1. Register as Student.
2. Open Student Home and browse available courses.
3. Request a course. The request is stored as Pending.
4. Wait for the owning mentor.
5. If approved, the course appears as Enrolled. Chat, announcements, and the mark sheet become available.
6. Open the mark sheet to see sectional, midterm, final, and total marks.
7. If rejected, the student can request again later.

### Mentor journey

1. Register as Mentor.
2. Create a course. The mentor becomes the owner.
3. Review pending requests on Mentor Home or the course manage page.
4. Approve, reject, or add a student.
5. Use class chat to talk with enrolled students.
6. Post announcements for official class notices.
7. Enter sectional, midterm, and final marks for enrolled students.

### Admin journey

1. Sign in with the platform admin account.
2. Review dashboard totals and recent activity.
3. Manage users, mentors, students, and courses.
4. Grant admin access when another trusted operator is needed.
5. Open any class to inspect chat, announcements, enrollments, and marks.

---

## 6. Technology stack

| Layer | Technology | Why it is used |
|---|---|---|
| Runtime | .NET 8 / ASP.NET Core 8 | Server-rendered academic web app with clear request handling |
| Language | C# | Application logic, controllers, hubs, and data access |
| UI | Razor Views (MVC) + Razor Pages (Identity) | Server-side pages for public, student, mentor, and admin screens |
| Styling | Bootstrap 5, custom CSS, a little page CSS | Clean academic layout without extra font libraries |
| Client script | JavaScript, jQuery (Identity validation), Bootstrap bundle | Forms, live chat, live announcements |
| Authentication | ASP.NET Core Identity | Accounts, passwords, cookies, and roles |
| Identity storage | Entity Framework Core + SQLite | Identity schema and migrations |
| Domain data access | Dapper + SQLite | Courses, students, enrollments, messages, announcements |
| Database | SQLite file `app.db` | Simple local persistence for the portal |
| Real-time | ASP.NET Core SignalR | Live class chat and live announcement delivery |
| Real-time client | Microsoft SignalR JavaScript client | Browser connection to the course hub |

Identity uses Entity Framework Core. Course, enrollment, chat, and announcement data use Dapper. Both share the same SQLite database.

---

## 7. Strategy and architecture

### 7.1 Application style

CoursePortal is a server-rendered MVC application. Pages are produced on the server. The browser is used mainly for forms, navigation, and the two live classroom features.

This keeps the academic screens simple and makes role checks happen on the server before a page is shown.

### 7.2 Separation of concerns

- **Controllers** handle student, mentor, course workspace, admin, and public pages.
- **Razor views** render each role’s screens.
- **Repositories** isolate SQL for courses, students, enrollments, messages, and announcements.
- **Helpers** centralize role redirects, course membership, admin seed values, and small UI text helpers.
- **CourseHub** handles live join, send, and broadcast for a course group.
- **DbInitializer** creates domain tables, indexes, sample courses, roles, and the default admin.

### 7.3 Data strategy

Domain tables are created on startup if they do not exist. Existing databases are upgraded in place when needed, for example by adding course ownership (`MentorUserId`) and a unique enrollment index.

Sample courses are inserted only when the course table is empty.

Identity tables are created through Entity Framework migrations. Domain tables are managed with Dapper SQL. This split keeps login/security on the standard Identity model while keeping classroom data queries direct and readable.

### 7.4 Enrollment strategy

Enrollment is a request process, not an instant join.

Statuses:

- **Pending** — student asked to join; class workspace is closed
- **Enrolled** — mentor or admin approved, or the student was added directly
- **Rejected** — request denied; student may request again

A unique index on student + course prevents duplicate enrollment rows.

### 7.5 Ownership strategy

Every course stores the Identity user id of its mentor. Mentor actions such as manage, approve, reject, and add student check that ownership on the server.

If older courses have no owner, startup assigns them to the first mentor account so the classroom rules still apply.

### 7.6 Membership strategy

Before a person can open chat or announcements, the app resolves membership:

1. Admin → allowed on every course
2. Mentor → allowed only if they own the course
3. Student → allowed only if enrolled
4. Anyone else → refused

The same membership check is used by the page controllers and by the SignalR hub, so a person cannot skip the page and join the live group without permission.

### 7.7 Real-time strategy

Each course has its own SignalR group, named from the course id.

When a member opens chat or announcements, the browser connects to `/hubs/course` and joins that course group. A sent chat message is saved first, then broadcast to the group. A posted announcement is saved, then broadcast to the same group.

If the connection drops, the client reconnects and joins the course again. If live delivery fails, the page still shows the history that was rendered from the database.

### 7.8 Security strategy

- Pages that belong to a role require that role.
- Course workspace pages require sign-in and membership.
- POST actions such as request, approve, reject, add student, post announcement, and save marks use anti-forgery tokens.
- Marks are limited to the allowed range for each part: 0–25, 0–35, and 0–40.
- Chat text is escaped before it is drawn in the browser.
- Message length is limited on the hub.
- Admin grant/revoke is available only to admins.
- The default admin cannot be demoted, and the last remaining admin cannot be removed.

### 7.9 UI strategy

The interface is academic and restrained:

- White surfaces, light gray page background, Bootstrap primary blue
- No extra font families
- Student and mentor screens use simple cards, stats, and tables
- Chat uses message bubbles and initials so a class conversation is easy to follow
- Announcements use a notice-board layout so official posts stay distinct from chat
- The admin panel stays operational and compact

The goal is a usable classroom UI, not a decorative marketing site.

---

## 8. Data stored by the platform

| Store | Contents |
|---|---|
| ASP.NET Identity tables | Users, password hashes, roles |
| Students | Student profile linked to the Identity user |
| Courses | Course details, active flag, owning mentor |
| Enrollments | Student, course, date, status, sectional/midterm/final marks |
| CourseMessages | Chat history for each course |
| CourseAnnouncements | Title, body, poster, time |
| Categories / Instructors | Supporting catalog tables created with the schema |

On a fresh database, three sample courses are seeded: Web Development, Database Systems, and Software Engineering.

---

## 9. How the application starts

1. The app reads the SQLite connection string.
2. Identity migrations are applied.
3. Domain tables, indexes, roles, sample courses, and the default admin are prepared.
4. MVC routes, Identity pages, and the course SignalR hub are mapped.
5. Users sign in and are sent to Student Home, Mentor Home, or Admin Home.

Local run command:

```bash
dotnet run --urls http://localhost:5150
```

---

## 10. What was delivered in this project

CoursePortal now includes:

1. Public catalog and informational pages  
2. Student and mentor registration with role-based homes  
3. Course request, approval, rejection, and direct add  
4. Mentor ownership of courses  
5. Per-course live chat with saved history  
6. Per-course one-way announcements with live updates  
7. Per-course mark sheets with sectional 25, midterm 35, final 40, and total 100  
8. Membership checks on pages and on the live hub  
9. Platform admin dashboard with god-mode oversight  
10. Admin-only granting of admin access  
11. Default admin account created on startup  
12. Student and mentor classroom UI for dashboards, chat, announcements, and marks  

---

## 11. Demo notes for the board

Suggested walkthrough:

1. Open the home page and show the live course list.
2. Sign in as a student, request a course, and show that chat is still closed.
3. Sign in as the course mentor, approve the request, then open class chat, post an announcement, and enter marks.
4. Return as the student, send a chat message, read the announcement, and open the mark sheet.
5. Sign in as admin and show users, courses, chats, announcements, marks, and admin grant/revoke.

Default admin email: `nasirmureed@gmail.com`  
The default admin password is set in the application seed and should be shared with the board privately, then changed after the demonstration.

---

## 12. Scope kept for later

The current portal does not include assignment submissions, file uploads, video lectures, or email notifications. Course marks are stored as sectional, midterm, and final totals. Those later features can be added on top of the same course, enrollment, and membership model.
