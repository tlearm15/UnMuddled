
<img src="wwwroot/images/logo_full.png" alt="UnMuddled" height="128">

*"Recycling Shouldn't be a Muddle*"

UnMuddled is Group 11's project for the Year 3 Group Project Module

## Prerequisites
- .Net 9 (https://dotnet.microsoft.com/en-us/download/dotnet/9.0)
- (optional) A C# IDE (JetBrains Rider or Visual Studio (2026/24) recommended) 

## Installation Instructions
- Install the software in the prerequisites for your operating system
- Inside the UnMuddled project folder, ensure the certs folder contains two files, `dev.pfx` and `ca.crt`, and that the project root contains a `.env` file. (these will be included in the final submission)

## Running the Project
**IDE**
- Open `GroupProject.sln` in your IDE of choice (Project was primarily developed in Visual Studio)
- Run the project (with http or https)
- Once the build completes and runs, the site should open in your default browser automatically as per IDE setup, however if it does not the site will be accessible at https://localhost:7290/ (if ran with https) or http://localhost:5283/ (if ran with http)

**CLI**
- Open the project folder in a terminal
- Run `dotnet run --project GroupProject.csproj`
- Once the build completes and runs, the site will be accessible at http://localhost:5283/

## Login Details
The site features test logins to test site functionality. These are - 

**Admin** - 

Email - admin@unmuddled.com 

Password - Admin1234!

**Staff** - 

Email - staff@unmuddled.com

Password - Staff1234!

**Member** -

Email - member@gmail.com

Password - Member1234!
