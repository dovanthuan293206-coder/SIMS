using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SIMS.Migrations
{
    [Migration("202603080001_AlignUsersSchema")]
    public partial class AlignUsersSchema : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'[Users]', N'U') IS NULL
    THROW 50000, 'The Users table does not exist.', 1;

IF COL_LENGTH(N'[Users]', N'Id') IS NULL
    ALTER TABLE [Users] ADD [Id] int IDENTITY(1,1) NOT NULL;

IF COL_LENGTH(N'[Users]', N'Address') IS NULL
    ALTER TABLE [Users] ADD [Address] nvarchar(max) NULL;

IF COL_LENGTH(N'[Users]', N'CreatedAt') IS NULL
    ALTER TABLE [Users] ADD [CreatedAt] datetime2 NULL;

IF COL_LENGTH(N'[Users]', N'Email') IS NULL
    ALTER TABLE [Users] ADD [Email] nvarchar(max) NULL;

IF COL_LENGTH(N'[Users]', N'Password') IS NULL
    ALTER TABLE [Users] ADD [Password] nvarchar(max) NULL;

IF COL_LENGTH(N'[Users]', N'Phone') IS NULL
    ALTER TABLE [Users] ADD [Phone] nvarchar(max) NULL;

IF COL_LENGTH(N'[Users]', N'Status') IS NULL
    ALTER TABLE [Users] ADD [Status] tinyint NOT NULL CONSTRAINT [DF_Users_Status] DEFAULT (0);

IF COL_LENGTH(N'[Users]', N'UpdatedAt') IS NULL
    ALTER TABLE [Users] ADD [UpdatedAt] datetime2 NULL;
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: the migration repairs an existing database and
            // dropping these columns could destroy existing data.
        }
    }
}
