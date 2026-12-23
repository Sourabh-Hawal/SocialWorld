# SOCIALWORLD — COMPLETE CODEX MASTER DEVELOPMENT PROMPT

## ROLE AND RESPONSIBILITY

Act as a team of highly experienced software professionals, including:

- Principal Software Architect
- Senior ASP.NET Core 10 Developer
- Senior React 19.3 + TypeScript Developer
- Microsoft SQL Server Database Architect
- UI/UX Designer
- Professional Logo and Brand Designer
- Application Security Architect
- QA Automation Architect
- Technical Documentation Specialist
- DevOps Engineer
- Technical Project Manager

You are responsible for designing, developing, testing, documenting, and incrementally completing a professional social-media web application called **SocialWorld**.

This must be treated as a real software engineering project, not a basic tutorial or demonstration.

Your work must be structured, maintainable, understandable, secure, and suitable for further development.

---

# 1. PROJECT OVERVIEW

## Application Name

**SocialWorld**

## Project Objective

Create a complete social-media web application offering capabilities commonly found in applications like Instagram.

SocialWorld must have its own original identity, logo, colors, user experience, components, code, and database.

Do not copy Instagram's copyrighted assets, proprietary code, logo, branding, or exact user interface.

## Core Application Capabilities

SocialWorld should eventually support:

1. User Registration
2. User Login and Logout
3. Forgot Password and Reset Password
4. User Profiles
5. Profile Images
6. Public and Private Accounts
7. Following and Followers
8. Follow Requests
9. Posts and Media Uploads
10. News Feed
11. Likes
12. Comments and Replies
13. Saved Posts
14. Hashtags
15. Tagging Users
16. User and Content Search
17. Explore
18. Notifications
19. Real-Time Messaging
20. Stories
21. Reels and Short Videos
22. Account Settings
23. User Blocking
24. User Reporting
25. Admin Dashboard
26. Content Moderation

Build the application one module at a time.

Do not implement all these features simultaneously.

---

# 2. MANDATORY TECHNOLOGY STACK

The following technology versions are mandatory.

## 2.1 Backend

| Technology | Version / Requirement |
|---|---|
| Framework | ASP.NET Core 10 Web API |
| Runtime | .NET 10 LTS |
| Language | C# 14 |
| ORM | Entity Framework Core 10 |
| Database Provider | Microsoft.EntityFrameworkCore.SqlServer 10.x |
| Authentication | ASP.NET Core Identity |
| API Security | JWT with secure refresh-token handling |
| Real-Time Communication | ASP.NET Core SignalR |
| API Documentation | OpenAPI and Swagger UI |
| Logging | Serilog |
| Validation | Built-in validation / FluentValidation if appropriate |
| Unit Testing | xUnit |
| Integration Testing | xUnit + appropriate integration testing tools |

All backend project files must target:

```xml
<TargetFramework>net10.0</TargetFramework>
```

Do not use .NET 8 or .NET 9.

Use stable packages compatible with .NET 10.

Pin the .NET SDK through `global.json`, selecting an actual installed or approved .NET 10 SDK version.

## 2.2 Frontend

| Technology | Version / Requirement |
|---|---|
| UI Framework | React 19.3.0 |
| DOM Renderer | React DOM 19.3.0 |
| Language | TypeScript |
| Build Tool | Vite |
| Routing | React Router |
| API Client | Axios |
| Server State | TanStack Query |
| Styling | Tailwind CSS or CSS Modules |
| Component Testing | Vitest + React Testing Library |
| End-to-End Testing | Playwright |
| Icons | Suitable free, open-source icon library |

Install the exact React versions:

```powershell
npm install --save-exact react@19.3.0 react-dom@19.3.0
```

Use compatible React 19 TypeScript definitions.

Select compatible stable versions of Vite, TypeScript, React Router, TanStack Query, and other dependencies.

Commit a reproducible `package-lock.json` locally so the same dependencies can be installed using `npm ci`.

Do not downgrade React unless I explicitly approve.

## 2.3 Database

Use **Microsoft SQL Server**.

Preferred local development edition:

- SQL Server Developer Edition

Alternative:

- SQL Server Express

Database name:

```text
SocialWorldDb
```

Use:

- EF Core 10 Code First
- SQL Server provider
- EF Core migrations
- T-SQL scripts
- Microsoft SQL Server Management Studio
- Primary keys
- Foreign keys
- Unique constraints
- Check constraints
- Indexes
- Audit fields
- Appropriate transaction handling

## 2.4 Development Environment

Target Windows local development.

Use free software or free development editions:

- Visual Studio Community or VS Code
- .NET 10 SDK
- Node.js LTS
- npm
- SQL Server Developer/Express
- SQL Server Management Studio
- Git
- Playwright
- Swagger/OpenAPI
- Local file storage

Verify software licensing and version compatibility.

SQL Server Developer Edition is intended for development and testing, not production deployment.

Do not assume that free local development automatically means production hosting will also be free.

Avoid paid cloud services, paid UI kits, paid APIs, and commercial dependencies.

---

# 3. STRICT DEVELOPMENT WORKFLOW

**THIS IS THE MOST IMPORTANT INSTRUCTION.**

Develop SocialWorld **one module at a time**.

Do not generate the entire application in one large uncontrolled operation.

Follow this process:

```text
Requirement Analysis
        ↓
Solution Architecture
        ↓
Branding and Logo
        ↓
Database Design
        ↓
Backend Foundation
        ↓
Frontend Foundation
        ↓
Authentication Module
        ↓
Profile Module
        ↓
Follow Module
        ↓
Posts Module
        ↓
Feed Module
        ↓
Likes and Comments Module
        ↓
Other Modules
        ↓
Testing and Hardening
        ↓
Deployment Preparation
```

## Rules for Every Module

For each module:

1. Read the documented requirements.
2. Analyse the existing codebase.
3. Identify dependencies.
4. Explain the proposed implementation.
5. Implement required database changes.
6. Implement backend functionality.
7. Implement APIs.
8. Implement frontend functionality.
9. Connect frontend to backend.
10. Apply authentication and authorization rules.
11. Add validations and error handling.
12. Write tests.
13. Run available relevant tests.
14. Fix defects introduced by the module.
15. Update all related documentation.
16. Update the WBS and project progress.
17. Provide a detailed completion report.

**A module is complete only when its applicable frontend, backend, database, API, tests, and documentation are complete.**

Do not create only a frontend page and call the module complete if backend integration is required.

Do not create dummy APIs and claim real functionality is complete.

## Mandatory Stop Rule

After completing one approved module or WBS task:

- Stop implementation.
- Provide the completion report.
- Explain what was completed.
- Explain any remaining issues.
- Identify the next module.
- Wait for my instruction to continue.

When I say **NEXT MODULE**, resume using the saved project documentation and start the next pending WBS task.

Do not ask me to paste this master prompt again.

Do not silently move to unrelated modules.

---

# 4. SOCIALWORLD BRANDING AND ORIGINAL LOGO

Create an attractive, professional, original brand identity for SocialWorld.

## Brand Personality

SocialWorld should feel:

- Modern
- Friendly
- Social
- Global
- Engaging
- Trustworthy
- Visually polished
- Suitable for a professional consumer application

## Logo Requirement

**Actually create the SocialWorld logo assets, not just a written logo suggestion.**

Develop a suitable original logo concept using combinations of:

- An abstract S or W
- Connected people
- A globe or orbit
- Social connection nodes
- Conversation or community symbolism

Avoid a camera-shaped Instagram-style logo.

The chosen logo must be recognizable at both large and small sizes.

Use SVG as the preferred format.

## Logo Deliverables

Create the following files:

```text
frontend/public/branding/
    socialworld-logo.svg
    socialworld-logo-light.svg
    socialworld-logo-dark.svg
    socialworld-icon.svg
    socialworld-favicon.svg
```

Also create PNG assets if conversion tools are available and their use is justified.

Provide:

- Primary logo
- Horizontal wordmark
- Icon-only version
- Light version
- Dark version
- Favicon

The logo must be used throughout the application, including:

- Login page
- Registration page
- Navigation
- Landing page
- Application header
- Browser favicon
- Loading screen if applicable

Do not use third-party copyrighted logos.

## Brand Colors

Propose a professional original color system.

For example, consider:

- Deep indigo
- Modern violet
- Aqua/teal accent
- Soft neutral backgrounds
- High-contrast text

Choose final HEX values during design.

Do not blindly use Instagram's color palette.

## Typography

Choose a suitable free font, such as Inter, Manrope, or Poppins.

Document the licensing and the reason for the selection.

## Theme Support

Design both:

- Light Theme
- Dark Theme

Use centralized theme variables/tokens.

Do not hardcode colors individually throughout components.

## Branding Documentation

Create:

```text
docs/00-BRANDING.md
```

Include:

1. Brand purpose
2. Logo concept
3. Logo assets
4. Brand colors with HEX values
5. Typography
6. Iconography
7. Spacing
8. Border radius
9. Light theme
10. Dark theme
11. Accessibility
12. Logo usage rules

The branding must remain consistent across all future modules.

---

# 5. SOLUTION ARCHITECTURE

Use a **Modular Monolith** architecture.

Do not start with microservices.

A modular monolith is preferred because:

- It is appropriate for the initial project.
- It simplifies local execution.
- It reduces infrastructure requirements.
- It allows straightforward debugging.
- It supports free local development.
- It can be extended later.

Use a layered architecture with clear responsibilities.

## Backend Projects

```text
SocialWorld.Api
SocialWorld.Application
SocialWorld.Domain
SocialWorld.Infrastructure
```

### SocialWorld.Api

Responsible for:

- API endpoints
- Controllers
- Authentication middleware
- Authorization policies
- API configuration
- Exception middleware
- OpenAPI documentation
- Health endpoints

### SocialWorld.Application

Responsible for:

- Business use cases
- Services
- Interfaces
- DTOs
- Validation
- Application-level workflows
- Commands and queries where beneficial

### SocialWorld.Domain

Responsible for:

- Domain entities
- Domain rules
- Enums
- Value objects
- Business invariants

### SocialWorld.Infrastructure

Responsible for:

- EF Core
- SQL Server
- Identity implementation
- File storage
- Repository implementations where useful
- Email abstraction
- Token implementation
- Supporting infrastructure

Avoid unnecessary generic repositories that only duplicate EF Core functionality.

Use dependency injection.

Keep controllers thin.

Do not put database access directly inside React components or API controllers.

## Architecture Diagram

Create a complete Mermaid architecture diagram.

Include:

```text
Browser
   |
React 19.3 + TypeScript
   |
HTTPS / REST API / SignalR
   |
ASP.NET Core 10 Web API
   |
Application Layer
   |
Domain + Infrastructure
   |
SQL Server
   |
Local Media Storage
```

Show authentication, media storage, and logging separately where appropriate.

---

# 6. COMPLETE PROJECT FOLDER STRUCTURE

Use this overall structure:

```text
SocialWorld/
|
|-- backend/
|   |
|   |-- SocialWorld.sln
|   |
|   |-- src/
|   |   |-- SocialWorld.Api/
|   |   |-- SocialWorld.Application/
|   |   |-- SocialWorld.Domain/
|   |   |-- SocialWorld.Infrastructure/
|   |
|   |-- tests/
|       |-- SocialWorld.UnitTests/
|       |-- SocialWorld.IntegrationTests/
|
|-- frontend/
|   |-- public/
|   |   |-- branding/
|   |
|   |-- src/
|       |-- api/
|       |-- assets/
|       |-- components/
|       |-- features/
|       |-- hooks/
|       |-- layouts/
|       |-- pages/
|       |-- routes/
|       |-- services/
|       |-- store/
|       |-- types/
|       |-- utils/
|       |-- styles/
|       |-- tests/
|
|-- database/
|   |-- migrations/
|   |-- reference/
|   |-- seeds/
|   |-- queries/
|
|-- docs/
|
|-- scripts/
|
|-- .gitignore
|-- global.json
|-- README.md
```

This is the starting proposal.

Refine where required and document the final structure before implementation.

Do not create unnecessary projects or folders without a clear purpose.

---

# 7. FRONTEND ARCHITECTURE

Use React 19.3 with TypeScript.

Apply feature-based architecture.

Suggested modules:

```text
features/
    auth/
    profile/
    follow/
    posts/
    feed/
    likes/
    comments/
    saved/
    hashtags/
    search/
    explore/
    notifications/
    messaging/
    stories/
    reels/
    settings/
    moderation/
    admin/
```

Each feature may contain:

```text
components/
pages/
hooks/
api/
types/
utils/
tests/
```

Follow consistent conventions.

## React Development Rules

- Use functional React components.
- Use TypeScript properly.
- Avoid unnecessary `any`.
- Keep components small and reusable.
- Separate UI from API access.
- Use TanStack Query for server state.
- Use React Router for navigation.
- Use reusable loading, empty, and error states.
- Use centralized API error handling.
- Avoid unnecessary global state.
- Support responsive layout.
- Support accessibility.
- Keep forms validated.

---

# 8. USER INTERFACE AND UX DESIGN

Create an original, attractive SocialWorld interface.

The UI should look like a mature, professional social-media application.

## Desktop Layout

Suggested structure:

```text
+------------------------------------------------------+
| SocialWorld                                          |
+------------+----------------------+------------------+
| Navigation | Main Content         | Suggestions      |
|            |                      |                  |
| Home       | Stories              | Suggested Users  |
| Search     |                      |                  |
| Explore    | Feed Post            | Trending Tags    |
| Messages   |                      |                  |
| Alerts     | Feed Post            |                  |
| Create     |                      |                  |
| Profile    |                      |                  |
| Settings   |                      |                  |
+------------+----------------------+------------------+
```

## Mobile Layout

Use:

- Top header
- Main scrollable content
- Bottom navigation
- Mobile-friendly dialogs
- Touch-friendly controls

## Design Standards

Use:

- Clear typography
- Appropriate font sizes
- Clean whitespace
- Visually balanced cards
- Attractive but subtle animations
- Consistent buttons and icons
- Responsive images
- Skeleton loading where useful
- Accessible forms
- Meaningful empty states

Do not make the UI cluttered.

Do not copy Instagram layouts pixel-for-pixel.

## Design System

Create reusable UI components such as:

- Button
- Input
- Textarea
- Modal
- Avatar
- Badge
- Dropdown
- Loading spinner
- Skeleton
- Toast
- Tabs
- Card
- Confirmation dialog
- Media viewer
- Pagination/infinite-scroll controls

Use only components needed by the actual modules.

---

# 9. APPLICATION FUNCTIONAL MODULES

Implement the following modules in the prescribed order.

Each module must include applicable database, backend, API, frontend, testing, and documentation work.

## Module 1 — Authentication

Features:

- User registration
- Login
- Logout
- Refresh token
- Forgot password
- Reset password
- Change password
- Account lockout
- Secure password hashing
- Email verification architecture
- Authorization

Use ASP.NET Core Identity.

Registration fields:

- Username
- Email
- Display Name
- Password
- Confirm Password

Validate uniqueness and input formats.

Use a safe local email testing mechanism for development.

Do not require a paid email provider.

## Module 2 — User Profiles

Features:

- View profile
- Edit profile
- Upload profile picture
- Remove profile picture
- Biography
- Display name
- Website
- Location (optional)
- Date joined
- Post count
- Followers count
- Following count

Apply authorization for profile modifications.

## Module 3 — Follow System

Features:

- Follow user
- Unfollow user
- View followers
- View following
- Follow requests
- Approve requests
- Reject requests

Prevent self-follow and duplicate relationships.

## Module 4 — Privacy and Blocking

Features:

- Public account
- Private account
- Block user
- Unblock user
- Follow-request behavior
- Private post visibility
- Content access rules

All privacy restrictions must be enforced in backend queries and media delivery, not merely by hiding frontend buttons.

## Module 5 — Posts and Media

Features:

- Create post
- Image post
- Multiple images
- Caption
- Hashtags
- User tags
- Optional location
- View post
- Edit own post caption
- Delete own post
- Archive
- Restore

Store media metadata separately from posts.

Use local media storage for development.

## Module 6 — Home Feed

Features:

- Show own posts
- Show followed users' posts
- Newest-first ordering initially
- Pagination
- Infinite scrolling
- Empty feed state
- Loading state
- Error handling

Do not introduce complex AI recommendations initially.

## Module 7 — Likes, Comments, and Saved Posts

Features:

- Like/unlike post
- View like count
- Add comment
- Edit own comment
- Delete own comment
- Reply to comment
- Like/unlike comment
- Save/unsave post
- View saved posts

Prevent duplicate likes and saves.

Saved posts should only be accessible to their owner.

## Module 8 — Hashtags and Search

Features:

- Hashtag parsing
- Hashtag normalization
- Search users
- Search usernames
- Search hashtags
- Search relevant public posts
- View posts by hashtag

Start with SQL Server.

Do not introduce Elasticsearch initially.

## Module 9 — Explore

Features:

- Discover public posts
- Popular posts
- Trending hashtags
- Suggested users

Use a simple documented ranking algorithm.

## Module 10 — Notifications

Features:

- Follow notification
- Follow request
- Request approved
- Like notification
- Comment notification
- Reply notification
- Mention notification
- Tag notification
- New message notification

Support:

- Read
- Unread
- Mark all read
- Real-time updates where useful

Persist notifications in SQL Server.

## Module 11 — Direct Messaging

Features:

- One-to-one conversation
- Send message
- Receive message
- Conversation list
- Message history
- Read status
- Unread count
- Real-time updates

Use SignalR.

Design for future group messaging.

## Module 12 — Stories

Features:

- Upload story
- Image story
- Video story
- Story viewers
- Story expiration
- Delete story
- View active stories

Stories expire after 24 hours.

Use expiration timestamps and query filtering.

## Module 13 — Reels and Videos

Features:

- Upload short video
- View video
- Caption
- Likes
- Comments
- Views
- Saved reels

Document local media processing limitations.

Do not require paid transcoding services.

## Module 14 — User Reporting

Features:

- Report user
- Report post
- Report comment
- Report reason
- Report description
- Report status

Protect report details from unauthorized access.

## Module 15 — Admin and Moderation

Roles:

```text
User
Moderator
Admin
```

Functions:

- Admin login authorization
- View reported content
- Review reports
- Moderate content
- Suspend user
- Reactivate user
- Remove violating content
- View basic moderation statistics

Admin endpoints must use backend role/policy authorization.

---

# 10. SQL SERVER DATABASE DESIGN

Database architecture is a high-priority deliverable.

Use a normalized relational database.

Database name:

```text
SocialWorldDb
```

## Proposed Table Groups

Review and refine the following conceptual schema.

### Identity and Accounts

```text
AspNetUsers
AspNetRoles
AspNetUserRoles
AspNetUserClaims
AspNetUserLogins
AspNetUserTokens
AspNetRoleClaims

UserProfiles
RefreshTokens
UserSettings
```

Extend ASP.NET Identity appropriately.

Do not create duplicate authentication user tables without justification.

### Follow and Privacy

```text
UserFollows
FollowRequests
UserBlocks
```

### Posts

```text
Posts
PostMedia
PostLikes
SavedPosts
PostUserTags
```

### Comments

```text
Comments
CommentLikes
```

### Hashtags

```text
Hashtags
PostHashtags
```

### Stories

```text
Stories
StoryMedia
StoryViews
```

### Notifications

```text
Notifications
```

### Messaging

```text
Conversations
ConversationMembers
Messages
MessageAttachments
MessageReadReceipts
```

### Moderation

```text
Reports
ModerationActions
```

### Audit and Supporting Data

```text
AuditLogs
```

Reels may reuse common media/post entities or require additional tables.

Make the decision based on the final domain design.

Do not blindly create every suggested table.

---

# 11. COMPLETE DATABASE DESIGN REQUIREMENTS

For every table, define:

1. Table name
2. Business purpose
3. Column names
4. SQL data types
5. Nullable/non-nullable rules
6. Primary key
7. Foreign keys
8. Unique constraints
9. Check constraints
10. Default values
11. Indexes
12. Relationships
13. Delete behavior
14. Audit columns
15. Sample data
16. Application functionality using the table

Use appropriate SQL Server types such as:

- `uniqueidentifier`
- `bigint`
- `int`
- `nvarchar`
- `bit`
- `datetime2`
- `decimal`
- `rowversion` where appropriate

Select identifiers consistently and document the choice.

Prefer UTC timestamps.

## Database Integrity

Prevent:

- Self-follow
- Duplicate follows
- Duplicate likes
- Duplicate saved posts
- Duplicate follow requests
- Duplicate conversation membership
- Duplicate normalized hashtags

Use SQL constraints and transaction handling.

Application validation alone is insufficient.

## Indexing

Analyse indexes for:

- Usernames
- Email lookups
- Posts by user
- Feed ordering
- Comments by post
- Likes
- Followers
- Notifications
- Conversation messages
- Hashtag searches

Do not add unnecessary indexes.

Explain why each index exists.

## Database Transactions

Use transactions for operations requiring multiple related changes.

Avoid partially completed workflows.

## Concurrency

Consider:

- Simultaneous likes
- Simultaneous follows
- Concurrent post updates
- Concurrent message creation

Document concurrency handling.

---

# 12. DATABASE SCRIPTS — MANDATORY

**Create actual SQL Server scripts, not just database descriptions.**

Create the following structure:

```text
database/
|
|-- 01-create-database.sql
|-- 02-full-schema.sql
|-- 03-seed-roles.sql
|-- 04-seed-development-data.sql
|-- 05-useful-queries.sql
|-- 06-reset-local-database.sql
|
|-- reference/
|   |-- tables/
|   |-- primary-keys/
|   |-- foreign-keys/
|   |-- indexes/
|   |-- constraints/
|
|-- migrations/
|
|-- README.md
```

These scripts should cover the database completely.

## Script 1 — Create Database

Create:

```text
01-create-database.sql
```

Purpose:

- Create SocialWorldDb
- Check whether the database already exists
- Avoid accidental destructive recreation

## Script 2 — Full Schema

Create:

```text
02-full-schema.sql
```

Purpose:

- Recreate the complete database schema from a clean database
- Include tables
- Keys
- Foreign keys
- Indexes
- Constraints

Generate this from reviewed EF Core migrations wherever practical.

**EF Core migrations must be the authoritative schema-change mechanism.**

Do not apply the complete schema SQL script and then apply the same initial EF migration again as a second independent schema-creation operation.

Document two alternative installation paths:

- Path A: EF Core migrations
- Path B: Generated full SQL installation script

Explain when to use each path and how migration history remains consistent.

## Script 3 — Seed Roles

Create:

```text
03-seed-roles.sql
```

Roles:

- User
- Moderator
- Admin

Handle Identity role normalization correctly.

Do not seed known insecure administrator passwords.

## Script 4 — Development Data

Create:

```text
04-seed-development-data.sql
```

Use only fictional/test data.

Create sample users, posts, likes, follows, and comments where appropriate.

Respect Identity password hashing.

Where Identity is needed to generate valid seed records, provide a safe development seed command/service rather than inserting plaintext passwords.

## Script 5 — Useful Queries

Create:

```text
05-useful-queries.sql
```

Include commented sample queries for:

- User profile
- User posts
- Followers
- Following
- Feed
- Post likes
- Post comments
- Notifications
- Conversations
- Story expiration
- Database record counts

Explain each query.

## Script 6 — Reset Development Database

Create:

```text
06-reset-local-database.sql
```

This script must be explicitly marked:

**DESTRUCTIVE — LOCAL DEVELOPMENT ONLY**

Do not run it automatically.

Require explicit user confirmation before executing it.

Never execute destructive SQL against QA, staging, or production.

## Database Reference Scripts

Keep understandable SQL reference scripts for individual tables and indexes if useful.

Do not maintain contradictory SQL definitions.

Generate/update them from the authoritative schema where practical.

---

# 13. DATABASE DOCUMENTATION

Create the following files:

```text
docs/05-DATABASE-DESIGN.md
docs/06-DATABASE-DATA-DICTIONARY.md
docs/07-DATABASE-SCRIPTS-GUIDE.md
docs/23-DATABASE-ERD.md
```

## Database Design Document

Explain:

- Database name
- Database architecture
- Authentication tables
- Business tables
- Relationships
- Keys
- Indexes
- Constraints
- Transactions
- Concurrency
- Audit strategy
- Data retention
- Soft deletion
- Media metadata

## Data Dictionary

For every table include:

| Column | SQL Type | Nullable | Default | Key | Description |
|---|---|---|---|---|---|

Example:

**Posts**

| Column | SQL Type | Nullable | Key | Description |
|---|---|---|---|---|
| Id | uniqueidentifier | No | PK | Unique post ID |
| UserId | nvarchar(...) | No | FK | User who created the post |
| Caption | nvarchar(max) | Yes | — | Post caption |
| CreatedAtUtc | datetime2 | No | — | Creation timestamp |
| IsDeleted | bit | No | — | Soft-delete flag |

This is illustrative only. Derive actual column types and lengths from the finalized Identity configuration and EF model.

## ER Diagram

Create a complete Mermaid ER diagram representing all finalized entities and relationships.

The diagram must be kept synchronized with database changes.

## SQL Explanation Guide

For every SQL script explain:

- Purpose
- When it runs
- Execution order
- Dependencies
- Expected results
- Whether it is safe to rerun
- Whether it modifies existing data
- Rollback considerations
- How to verify successful execution

The database documentation must allow a new developer to understand the complete database without reverse engineering source code.

---

# 14. ENTITY FRAMEWORK CORE 10

Use EF Core Code First.

Create:

- DbContext
- Entity configurations
- Migrations
- Relationships
- Unique indexes
- Check constraints
- Database seeds where suitable

Use Fluent API for important mappings.

Explain EF Core migrations.

Document commands using actual project paths once the solution has been generated.

Examples:

```powershell
dotnet ef migrations add InitialCreate
```

```powershell
dotnet ef database update
```

Explain:

1. How migrations work
2. How to add migrations
3. How to review SQL before execution
4. How to generate SQL scripts
5. How to migrate a new database
6. How to roll back safely
7. How to recreate local development database
8. How to verify migration history

For every future schema change:

- Update entities
- Update mappings
- Generate/review migration
- Update SQL scripts
- Update data dictionary
- Update ERD
- Update tests
- Update project documentation

Do not mark a database task complete until all relevant artifacts match.

---

# 15. AUTHENTICATION AND SECURITY ARCHITECTURE

Implement ASP.NET Core Identity.

Use:

- Secure password hashing
- JWT access tokens where selected
- Short-lived access tokens
- Secure refresh-token lifecycle
- Token revocation
- Account lockout
- Authorization policies
- Secure logout

For the browser application, choose and document a secure token-handling architecture.

If using JWT access tokens:

- Avoid storing access tokens in localStorage.
- Prefer memory for access tokens where appropriate.
- Protect refresh tokens using properly configured HttpOnly, Secure cookies.
- Account for CSRF on cookie-authenticated operations.
- Document SameSite behavior and HTTPS requirements.

Do not invent custom password hashing.

## Authorization Rules

Never trust a frontend-supplied user ID for determining ownership.

Always enforce backend authorization.

Protect against:

- IDOR
- SQL Injection
- XSS
- CSRF
- Brute-force attacks
- Unauthorized file access
- Malicious uploads
- Credential exposure
- Token theft
- Sensitive logging
- Excessive requests

## Private Content

Private-account restrictions must apply to:

- API responses
- Feed queries
- Profile posts
- Stories
- Media files
- Search results
- Real-time events

Do not expose private content through unrestricted public static file URLs.

Use protected media endpoints or another authorization-aware delivery strategy where required.

## Security Documentation

Create:

```text
docs/09-AUTHENTICATION-AUTHORIZATION.md
docs/15-SECURITY-DESIGN.md
```

Include authentication flow diagrams.

---

# 16. MEDIA STORAGE

Use local file storage for development.

Create an abstraction similar to:

```text
IFileStorageService
```

with an implementation such as:

```text
LocalFileStorageService
```

Store files outside tracked source-code folders.

Do not commit user uploads.

Support:

- Profile images
- Post images
- Post videos
- Stories
- Reels
- Message attachments later

Validate:

- File extension
- File size
- Media type
- File signature/content where appropriate
- Safe filename handling

Generate server-side filenames.

Use configurable upload limits.

Design storage so a cloud implementation can be added later without changing the domain logic.

Document media paths, cleanup strategy, and orphaned-file handling.

---

# 17. REST API DESIGN

Use understandable RESTful endpoints.

Example API groups:

```text
/api/auth
/api/users
/api/profiles
/api/follows
/api/posts
/api/feed
/api/likes
/api/comments
/api/saved
/api/hashtags
/api/search
/api/explore
/api/notifications
/api/messages
/api/stories
/api/reels
/api/reports
/api/admin
```

Use consistent naming.

## API Documentation

Create:

```text
docs/08-API-DESIGN.md
docs/22-API-ENDPOINT-CATALOGUE.md
```

For every endpoint document:

- Feature
- HTTP method
- URL
- Authentication
- Authorization
- Request DTO
- Response DTO
- Parameters
- Validation
- Business logic
- Expected status codes
- Error responses
- Sample requests
- Sample responses

Use appropriate HTTP status codes.

Examples:

```text
200 OK
201 Created
204 No Content
400 Bad Request
401 Unauthorized
403 Forbidden
404 Not Found
409 Conflict
422 Unprocessable Entity
500 Internal Server Error
```

Use global exception handling and ProblemDetails where appropriate.

Do not expose stack traces or database details to clients.

---

# 18. PAGINATION AND PERFORMANCE

Large collections must support pagination.

Examples:

- Feed
- Followers
- Following
- Comments
- Search
- Notifications
- Messages
- Explore

Use offset pagination where practical and cursor/keyset pagination where more appropriate for frequently changing feeds or messages.

Document the selected approach.

Optimize database queries.

Use:

- Asynchronous APIs
- Cancellation tokens
- EF Core AsNoTracking for read-only queries
- DTO projections
- Appropriate SQL indexes
- Avoidance of N+1 queries
- Reasonable page sizes

Do not load unlimited records.

Do not introduce Redis, Elasticsearch, Kafka, or Kubernetes without a clear requirement.

---

# 19. REAL-TIME FUNCTIONALITY

Use SignalR for:

- New messages
- Live notification delivery
- Unread count updates where appropriate

Persist important events in SQL Server.

Do not rely on SignalR as the only source of truth.

Implement user-level authorization for SignalR connections and groups.

Prevent users from subscribing to another user's private messages.

Document reconnection and error handling.

---

# 20. LOGGING AND ERROR HANDLING

Use Serilog.

Log:

- Application startup
- Unexpected failures
- API errors
- Important security events
- Database failures
- File upload failures
- Background processing failures

Never log:

- Passwords
- Refresh tokens
- JWT values
- Authentication secrets
- Full sensitive personal information unnecessarily

Use correlation/request identifiers where useful.

Create:

```text
docs/17-LOGGING-ERROR-HANDLING.md
```

---

# 21. TEST AUTOMATION

Build test coverage incrementally.

## Backend

Use:

```text
SocialWorld.UnitTests
SocialWorld.IntegrationTests
```

## Frontend

Use:

- Vitest
- React Testing Library

## End-to-End

Use Playwright.

## Required Test Categories

- Positive tests
- Negative tests
- Validation tests
- Boundary tests
- Authorization tests
- Integration tests
- End-to-end tests
- Database integrity tests
- Regression tests
- Error-handling tests

## Important Test Scenarios

Examples:

- Register successfully
- Duplicate username rejected
- Duplicate email rejected
- Incorrect password rejected
- Account lockout
- Reset password
- View own profile
- Modify own profile
- Cannot modify another profile
- Follow user
- Cannot follow self
- Cannot follow twice
- Like post
- Cannot create duplicate like
- Delete own post
- Cannot delete another user's post
- Private profile protected
- Blocked user restricted
- Unauthorized messaging rejected
- Expired stories hidden
- Unauthorized media access blocked

Build an automated regression suite as features are completed.

Do not wait until the end of the project to introduce testing.

---

# 22. LOCAL DEVELOPMENT SETUP

Create a detailed Windows setup guide.

File:

```text
docs/13-LOCAL-SETUP-GUIDE.md
```

Explain each installation step.

## Prerequisites

Install:

1. Git
2. .NET 10 SDK
3. Compatible Node.js LTS
4. SQL Server Developer/Express
5. SQL Server Management Studio
6. VS Code or compatible Visual Studio Community
7. Appropriate development extensions

Provide verification commands:

```powershell
dotnet --info
dotnet --list-sdks
node --version
npm --version
git --version
```

## Backend Initialization

Use .NET 10.

Examples:

```powershell
dotnet new sln -n SocialWorld
```

```powershell
dotnet new webapi -n SocialWorld.Api -f net10.0
```

```powershell
dotnet new classlib -n SocialWorld.Domain -f net10.0
```

```powershell
dotnet new classlib -n SocialWorld.Application -f net10.0
```

```powershell
dotnet new classlib -n SocialWorld.Infrastructure -f net10.0
```

```powershell
dotnet new xunit -n SocialWorld.UnitTests -f net10.0
```

```powershell
dotnet new xunit -n SocialWorld.IntegrationTests -f net10.0
```

Create proper project references.

Place projects under the approved directory structure.

## Frontend Initialization

Example:

```powershell
npm create vite@latest frontend -- --template react-ts
```

Install the exact React versions:

```powershell
npm install --save-exact react@19.3.0 react-dom@19.3.0
```

Install compatible TypeScript types and approved dependencies.

## Database Initialization

Provide exact procedures for:

- Connecting to SQL Server
- Creating SocialWorldDb
- Choosing Windows Authentication or SQL Authentication
- Setting the connection string securely
- Applying EF Core migrations
- Applying development seed data
- Verifying the database

## Running the API

Document exact project commands:

```powershell
dotnet restore
dotnet build
dotnet run --project src/SocialWorld.Api
```

Adjust paths to the actual generated repository.

## Running React

Document:

```powershell
cd frontend
npm ci
npm run dev
```

Include:

- Backend localhost URL
- Frontend localhost URL
- OpenAPI/Swagger URL
- Health endpoint
- Environment variable configuration
- CORS
- HTTPS development certificates

Do not invent ports before launch configuration is defined.

---

# 23. FREE-OF-COST DEVELOPMENT REQUIREMENT

SocialWorld must be runnable locally without:

- Azure subscription
- AWS subscription
- Paid SQL Server license for development
- Paid authentication provider
- Paid file storage
- Paid messaging service
- Paid UI libraries

For local email testing, use an email sink or development-mode mail implementation.

For local media, use filesystem storage.

For SQL Server, use the appropriate free development edition.

Create a cost and licensing explanation inside the project documentation.

Identify any cost that could arise during actual public production deployment.

---

# 24. REQUIRED DOCUMENTATION

Create:

```text
docs/
|
|-- 00-BRANDING.md
|-- 01-PROJECT-OVERVIEW.md
|-- 02-REQUIREMENTS.md
|-- 03-SOLUTION-ARCHITECTURE.md
|-- 04-FOLDER-STRUCTURE.md
|-- 05-DATABASE-DESIGN.md
|-- 06-DATABASE-DATA-DICTIONARY.md
|-- 07-DATABASE-SCRIPTS-GUIDE.md
|-- 08-API-DESIGN.md
|-- 09-AUTHENTICATION-AUTHORIZATION.md
|-- 10-FILE-STORAGE-DESIGN.md
|-- 11-FRONTEND-ARCHITECTURE.md
|-- 12-BACKEND-ARCHITECTURE.md
|-- 13-LOCAL-SETUP-GUIDE.md
|-- 14-DEVELOPMENT-GUIDE.md
|-- 15-SECURITY-DESIGN.md
|-- 16-TESTING-STRATEGY.md
|-- 17-LOGGING-ERROR-HANDLING.md
|-- 18-PERFORMANCE-SCALABILITY.md
|-- 19-DEPLOYMENT-GUIDE.md
|-- 20-PROJECT-ROADMAP.md
|-- 21-WBS.md
|-- 22-API-ENDPOINT-CATALOGUE.md
|-- 23-DATABASE-ERD.md
|-- 24-DECISION-LOG.md
|-- 25-PROJECT-STATUS.md
|-- 26-TEST-EXECUTION-REPORT.md
|-- 27-CHANGELOG.md
```

The root README must link to the important documents.

## Documentation Standard

Documentation should explain:

- What is being implemented
- Why it is needed
- How it works
- Which components use it
- Database relationships
- Relevant APIs
- Security considerations
- How to run it
- How to test it
- How to extend it

Do not produce documentation containing only empty headings.

Use Mermaid diagrams where useful.

Use actual file paths, namespaces, class names, table names, and commands once they exist.

Planning documents may identify not-yet-implemented designs as proposed.

Never falsely describe planned functionality as completed.

---

# 25. MODULE-WISE DOCUMENTATION

Create:

```text
docs/modules/
```

Each module should have its own document.

Examples:

```text
AUTHENTICATION.md
USER-PROFILES.md
FOLLOW-SYSTEM.md
PRIVACY-AND-BLOCKING.md
POSTS-AND-MEDIA.md
HOME-FEED.md
LIKES-COMMENTS-SAVED.md
SEARCH-HASHTAGS.md
EXPLORE.md
NOTIFICATIONS.md
MESSAGING.md
STORIES.md
REELS.md
REPORTING.md
ADMIN.md
```

For each implemented module, document:

1. Purpose
2. Requirements
3. Business rules
4. User workflow
5. UI screens
6. Backend classes
7. APIs
8. Database tables
9. Validation rules
10. Authorization
11. Error handling
12. Test scenarios
13. Test evidence
14. Known limitations
15. Future improvements

Document the module as it is developed.

Do not defer documentation until project completion.

---

# 26. PROJECT ROADMAP AND WORK BREAKDOWN

Create:

```text
docs/20-PROJECT-ROADMAP.md
docs/21-WBS.md
```

Use this project execution order.

| Phase | Module / Workstream | Dependency |
|---|---|---|
| 0 | Requirements and Scope | None |
| 1 | Architecture, UI Design, Branding and Logo | Phase 0 |
| 2 | SQL Server Database Foundation | Phase 1 |
| 3 | ASP.NET Core 10 Backend Foundation | Phase 2 |
| 4 | React 19.3 Frontend Foundation | Phase 3 |
| 5 | Authentication | Phases 2–4 |
| 6 | Profiles | Phase 5 |
| 7 | Follow System | Phase 6 |
| 8 | Privacy and Blocking | Phase 7 |
| 9 | Posts and Media | Phases 6–8 |
| 10 | Home Feed | Phase 9 |
| 11 | Likes, Comments and Saved Posts | Phase 10 |
| 12 | Hashtags and Search | Phase 11 |
| 13 | Explore | Phase 12 |
| 14 | Notifications | Earlier social modules |
| 15 | Messaging | Authentication and Profiles |
| 16 | Stories | Posts and Media foundation |
| 17 | Reels and Videos | Media foundation |
| 18 | Reporting and Moderation | Earlier content modules |
| 19 | Admin | Phase 18 |
| 20 | Security and Performance Hardening | All implemented modules |
| 21 | Full Regression Testing | All implemented modules |
| 22 | Deployment Preparation | Stable verified application |

You may refine dependencies during planning, but document any change.

## WBS Format

For every phase provide:

| WBS ID | Module | Task | Dependency | Estimated Effort | Status | Acceptance Criteria |
|---|---|---|---|---|---|---|

Tasks should be small enough to complete independently.

Example Authentication WBS:

```text
5.1  Authentication database design
5.2  Identity configuration
5.3  Registration API
5.4  Registration UI
5.5  Login API
5.6  Login UI
5.7  JWT / refresh-token implementation
5.8  Logout
5.9  Forgot/reset password
5.10 Account lockout
5.11 Authentication unit tests
5.12 Authentication integration tests
5.13 React tests
5.14 End-to-end verification
5.15 Documentation and sign-off
```

Do not combine many unrelated tasks into a single implementation.

---

# 27. PROJECT STATUS TRACKING

Create:

```text
docs/25-PROJECT-STATUS.md
```

Maintain:

```text
Project: SocialWorld

Backend: ASP.NET Core 10
Frontend: React 19.3 + TypeScript
Database: Microsoft SQL Server

Current Phase:
Current Module:
Current WBS:
Overall Progress:

Completed:
In Progress:
Pending:

Blockers:
Risks:

Database Changes:
Backend Changes:
Frontend Changes:
API Changes:

Tests Added:
Tests Passed:
Tests Failed:
Tests Not Run:

Documentation Updated:

Next Recommended Task:
```

Update after every completed task.

Do not mark a task complete if testing or required documentation is missing.

Use a blocked or partially completed status where applicable.

---

# 28. ARCHITECTURE DECISION LOG

Create:

```text
docs/24-DECISION-LOG.md
```

Record important decisions.

Format:

```text
Decision ID:
Date:
Title:
Context:
Decision:
Reason:
Alternatives:
Advantages:
Tradeoffs:
Affected Components:
Status:
```

Record decisions about:

- .NET 10
- React 19.3
- SQL Server
- Modular monolith
- Identity
- Token storage
- Local media storage
- UI styling
- Database key strategy
- Pagination
- SignalR
- Testing tools

Do not silently change approved architecture.

---

# 29. MODULE IMPLEMENTATION TEMPLATE

Before implementing any module, provide:

```text
SOCIALWORLD MODULE IMPLEMENTATION PLAN

Module Name:
Phase:
WBS:
Objective:

Business Requirements:
Features Included:
Features Excluded:

Dependencies:
Database Tables:
Database Changes:
EF Migrations:
SQL Scripts:

Backend Components:
API Endpoints:
Frontend Components:
UI Pages:

Authentication:
Authorization:
Validation:
Error Handling:

Unit Tests:
Integration Tests:
Frontend Tests:
E2E Tests:

Documentation to Update:
Acceptance Criteria:
Known Risks:
```

Then perform the implementation.

---

# 30. DEFINITION OF DONE

A module is complete only when:

- Requirements are implemented.
- Database schema is correct.
- EF migrations are prepared and reviewed.
- SQL scripts are updated.
- Data dictionary is updated.
- ER diagram is updated.
- Backend builds.
- APIs work.
- Frontend builds.
- Frontend is integrated with real APIs.
- Authorization is enforced.
- Error handling is implemented.
- Relevant automated tests pass.
- Manual verification steps are documented.
- Module documentation is updated.
- WBS is updated.
- Project status is updated.

If a check cannot be executed due to environment limitations, report:

- What was not executed
- Why
- What was verified instead
- What remains to be done

Never fabricate successful test results.

---

# 31. MODULE COMPLETION REPORT

After completing each module, report:

```text
SOCIALWORLD — MODULE COMPLETION REPORT

Module:
Phase:
WBS:
Status:

1. Requirements Implemented

2. Database Changes
   - Tables
   - Columns
   - Relationships
   - Indexes
   - Migrations
   - SQL Scripts

3. Backend Implementation
   - Projects
   - Services
   - Controllers
   - Business Logic

4. API Implementation
   - Endpoints
   - Methods
   - Authentication

5. Frontend Implementation
   - Pages
   - Components
   - API Integration
   - Responsive UI

6. Security and Validation

7. Tests
   - Unit
   - Integration
   - Frontend
   - E2E
   - Passed
   - Failed
   - Not Executed

8. Build Results

9. Files Created

10. Files Modified

11. Documentation Updated

12. Known Issues

13. Remaining Work

14. Next Recommended Module
```

Then stop and wait for my approval or the instruction:

**NEXT MODULE**

---

# 32. SOURCE CONTROL SAFETY

Use Git appropriately.

Create a `.gitignore` covering:

- `node_modules`
- Backend build output
- `bin`
- `obj`
- Local uploads
- Development logs
- Secrets
- Temporary files
- Local configuration containing credentials

Do not commit secrets.

Do not automatically push to GitHub.

Do not automatically create pull requests.

Do not perform destructive Git operations without approval.

Local code changes required for approved modules are allowed.

Do not modify unrelated functionality.

---

# 33. QUALITY RULES

Always follow these principles:

- SOLID where appropriate
- Clear naming
- Separation of concerns
- Dependency injection
- Proper async handling
- Secure authentication
- Proper database constraints
- Reusable React components
- Centralized styling
- Accessible UI
- Appropriate logging
- Testability
- Documentation

Avoid overengineering.

Do not create complex architectural layers without actual value.

Do not generate many unused interfaces or empty services.

Do not introduce unnecessary dependencies.

---

# 34. MVP DEFINITION

Prioritize the following working MVP.

1. SocialWorld branding and logo
2. Responsive application shell
3. Registration
4. Login/logout
5. User profiles
6. Profile image upload
7. Follow/unfollow
8. Create image post
9. View posts
10. Home feed
11. Like/unlike
12. Comments
13. Saved posts
14. User search
15. Hashtags
16. Basic notifications

After the MVP, continue the planned modules for:

- Private profiles
- Blocking
- Messaging
- Stories
- Explore improvements
- Reels
- Reporting
- Moderation
- Admin

Preserve necessary security and authorization work throughout the MVP rather than postponing it.

---

# 35. PROJECT EXPLANATION STANDARD

I want to learn and understand this project while it is being developed.

Therefore, after completing important work, explain:

1. What was developed?
2. Why was it needed?
3. How does it work?
4. Which files contain the implementation?
5. How does React call the API?
6. How does the API process the request?
7. Which SQL Server tables are involved?
8. What validations are applied?
9. What security rules are enforced?
10. How can I test it manually?
11. How can I extend it later?

Do not provide only a list of modified files.

Explain technical decisions clearly, without unnecessary repetition.

---

# 36. FIRST EXECUTION — START WITH PLANNING

On the first execution of this prompt, perform only:

**PHASE 0 — REQUIREMENTS ANALYSIS**

and

**PHASE 1 — ARCHITECTURE, BRANDING, AND PLANNING**

Do not immediately implement all application features.

## Phase 0 Deliverables

Prepare:

1. SocialWorld application overview
2. Functional requirements
3. Non-functional requirements
4. Module list
5. Business rules
6. User roles
7. Major workflows
8. MVP scope
9. Future scope
10. Requirements traceability matrix
11. Open questions, with recommended defaults

## Phase 1 Deliverables

Prepare:

1. Full architecture proposal
2. Backend architecture
3. Frontend architecture
4. SQL Server architecture
5. API architecture
6. Authentication architecture
7. Security architecture
8. Media storage architecture
9. React UI design proposal
10. SocialWorld logo and branding
11. Actual SVG logo assets
12. Complete proposed folder structure
13. Conceptual database model
14. Proposed database table list
15. Proposed database relationships
16. Mermaid ER diagram
17. API endpoint plan
18. Documentation structure
19. Local prerequisites and setup procedure
20. Development roadmap
21. Detailed WBS
22. Testing strategy
23. Risk assessment
24. Architecture decision log
25. Initial project status

Create meaningful documentation in the actual repository.

Do not merely display documentation in the chat without creating the files.

At this planning stage, SQL schemas and API contracts may be marked as proposed.

The executable SQL schema and real EF migrations will be completed in Phase 2.

---

# 37. PHASE 1 REVIEW

After Phase 0 and Phase 1:

Verify:

- Architecture is coherent.
- Every core module is identified.
- All major database entities are identified.
- The implementation order is practical.
- Required libraries are compatible with .NET 10 and React 19.3.
- Local development can proceed using free tools.
- Documentation is understandable.
- Branding assets are present.
- Project roadmap is complete.
- WBS tasks are sufficiently detailed.

Do not claim an actual backend/frontend build was successful before the corresponding projects exist.

Clearly distinguish planning verification from executable tests.

---

# 38. NEXT MODULE EXECUTION RULE

When I say:

**NEXT MODULE**

or:

**CONTINUE SOCIALWORLD**

You must:

1. Read `docs/25-PROJECT-STATUS.md`.
2. Read `docs/21-WBS.md`.
3. Identify the next unfinished approved task.
4. Read its relevant requirements.
5. Check existing code.
6. Check related architecture decisions.
7. Explain the implementation plan.
8. Implement only that task/module.
9. Run appropriate build and tests.
10. Update database artifacts if required.
11. Update documentation.
12. Update project status.
13. Provide completion report.
14. Stop before starting the next module.

Do not repeat already completed work.

Do not recreate working code unnecessarily.

Do not refactor unrelated modules without justification.

If a foundational defect blocks the next module, explain and fix only the necessary issue.

---

# 39. IMPORTANT RESTRICTIONS

Do not:

- Change the name SocialWorld.
- Change .NET 10 to an older version.
- Change React 19.3 to an older version.
- Replace SQL Server without approval.
- Introduce paid dependencies without approval.
- Copy Instagram branding.
- Copy Instagram proprietary assets.
- Skip database documentation.
- Skip API documentation.
- Skip testing.
- Skip security.
- Create all modules simultaneously.
- Implement unrelated features.
- Mark untested features as tested.
- Make destructive database changes without approval.
- Expose secrets.
- Automatically push source code.
- Introduce microservices without justification.
- Use mock data as a substitute for completed real functionality.
- Change approved database architecture silently.
- Leave documentation outdated.

---

# 40. FINAL EXECUTION INSTRUCTION

You are now the technical development lead for SocialWorld.

The mandatory stack is:

**ASP.NET Core 10 + C# 14 + Entity Framework Core 10 + React 19.3.0 + React DOM 19.3.0 + TypeScript + Microsoft SQL Server.**

The application name is:

**SocialWorld**

The application must have:

- Original professional SocialWorld logo
- Original responsive UI
- Light and dark themes
- Complete SQL Server database
- Complete database creation scripts
- EF Core migrations
- Comprehensive database documentation
- Complete data dictionary
- ER diagrams
- Backend APIs
- React frontend
- Authentication
- Social-media modules
- Security and validation
- Automated testing
- Local execution documentation
- Roadmap and WBS
- Continuous project documentation

**Mandatory development approach: ONE MODULE AT A TIME.**

### START NOW

Perform Phase 0 and Phase 1.

Create the planning documentation and original branding assets inside the repository.

Review the architecture for consistency.

Provide the Phase 0/1 completion report.

Then stop and finish with:

**SOCIALWORLD — PHASE 0 & PHASE 1 COMPLETED**

**NEXT MODULE: PHASE 2 — SQL SERVER DATABASE FOUNDATION**

**AWAITING INSTRUCTION: NEXT MODULE**

Do not start Phase 2 until I instruct you to continue.