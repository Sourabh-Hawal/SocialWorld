# SocialWorld

![Approved static SocialWorld logo](../SocialWorld_Frontend/public/branding/socialworld-approved-logo.png)

Original social-media application planned with ASP.NET Core 10, C#14, EF Core 10, SQL Server, and React/React DOM exactly 19.3.0 + TypeScript.

The implemented application includes authentication and session recovery, profiles, follows, privacy/blocking, protected image posts, the home feed, likes, comments/replies, private saved posts, Unicode hashtags and search for people, hashtags and public posts. Eight EF migrations define 24 application tables plus migration history on `(localdb)\MSSQLLocalDB`; existing data is preserved. Follow the current phase checkpoint in [status](docs/25-PROJECT-STATUS.md) and actual verification evidence in [the test report](docs/26-TEST-EXECUTION-REPORT.md). Frontend assets belong in [SocialWorld_Frontend](../SocialWorld_Frontend/); backend source and canonical docs belong here. Continue one whole phase per user instruction.

Start with [status](docs/25-PROJECT-STATUS.md), [WBS](docs/21-WBS.md), [requirements](docs/02-REQUIREMENTS.md), [architecture](docs/03-SOLUTION-ARCHITECTURE.md) and [setup](docs/13-LOCAL-SETUP-GUIDE.md). Review [the local branding specimen](../SocialWorld_Frontend/design/brand-preview.html). The [saved master brief](docs/MASTER-DEVELOPMENT-BRIEF.md) remains the project requirement source.

## Documentation

- [00-BRANDING](docs/00-BRANDING.md)
- [01-PROJECT-OVERVIEW](docs/01-PROJECT-OVERVIEW.md)
- [02-REQUIREMENTS](docs/02-REQUIREMENTS.md)
- [03-SOLUTION-ARCHITECTURE](docs/03-SOLUTION-ARCHITECTURE.md)
- [04-FOLDER-STRUCTURE](docs/04-FOLDER-STRUCTURE.md)
- [05-DATABASE-DESIGN](docs/05-DATABASE-DESIGN.md)
- [06-DATABASE-DATA-DICTIONARY](docs/06-DATABASE-DATA-DICTIONARY.md)
- [07-DATABASE-SCRIPTS-GUIDE](docs/07-DATABASE-SCRIPTS-GUIDE.md)
- [08-API-DESIGN](docs/08-API-DESIGN.md)
- [09-AUTHENTICATION-AUTHORIZATION](docs/09-AUTHENTICATION-AUTHORIZATION.md)
- [10-FILE-STORAGE-DESIGN](docs/10-FILE-STORAGE-DESIGN.md)
- [11-FRONTEND-ARCHITECTURE](docs/11-FRONTEND-ARCHITECTURE.md)
- [12-BACKEND-ARCHITECTURE](docs/12-BACKEND-ARCHITECTURE.md)
- [13-LOCAL-SETUP-GUIDE](docs/13-LOCAL-SETUP-GUIDE.md)
- [14-DEVELOPMENT-GUIDE](docs/14-DEVELOPMENT-GUIDE.md)
- [15-SECURITY-DESIGN](docs/15-SECURITY-DESIGN.md)
- [16-TESTING-STRATEGY](docs/16-TESTING-STRATEGY.md)
- [17-LOGGING-ERROR-HANDLING](docs/17-LOGGING-ERROR-HANDLING.md)
- [18-PERFORMANCE-SCALABILITY](docs/18-PERFORMANCE-SCALABILITY.md)
- [19-DEPLOYMENT-GUIDE](docs/19-DEPLOYMENT-GUIDE.md)
- [20-PROJECT-ROADMAP](docs/20-PROJECT-ROADMAP.md)
- [21-WBS](docs/21-WBS.md)
- [22-API-ENDPOINT-CATALOGUE](docs/22-API-ENDPOINT-CATALOGUE.md)
- [23-DATABASE-ERD](docs/23-DATABASE-ERD.md)
- [24-DECISION-LOG](docs/24-DECISION-LOG.md)
- [25-PROJECT-STATUS](docs/25-PROJECT-STATUS.md)
- [26-TEST-EXECUTION-REPORT](docs/26-TEST-EXECUTION-REPORT.md)
- [27-CHANGELOG](docs/27-CHANGELOG.md)

## Continue safely

Next module: Phase 2 — SQL Server Database Foundation. Say NEXT MODULE to resume the next unfinished approved task. Read status/WBS/brief and inspect existing code first; implement only the approved scope, run applicable checks, update documents/report and stop.

Current persistence environment: SDK 10.0.400, EF/Identity/tool 10.0.13 and user-selected (localdb)\MSSQLLocalDB using Windows authentication. See [setup](docs/13-LOCAL-SETUP-GUIDE.md) for locked restore/build/test commands and alternative EF/generated-SQL installation paths. Recheck the earlier Node 16 and Git/PATH readiness issues before their dependent phases. API/frontend URLs are defined only when those projects exist.

