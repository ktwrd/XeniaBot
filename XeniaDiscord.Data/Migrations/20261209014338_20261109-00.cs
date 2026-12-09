using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace XeniaDiscord.Data.Migrations
{
    /// <inheritdoc />
    public partial class _2026110900 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ServerLogChannel_ServerLogGuilds_ServerLogGuildGuildId",
                table: "ServerLogChannel");

            migrationBuilder.DropIndex(
                name: "IX_ServerLogChannel_ServerLogGuildGuildId",
                table: "ServerLogChannel");

            migrationBuilder.DropColumn(
                name: "ServerLogGuildGuildId",
                table: "ServerLogChannel");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:discord_snapshot_source", "unknown,member_joined,member_updated,user_updated,user_left,user_banned,user_unbanned,role_created,role_updated,role_deleted,joined_guild,left_guild,guild_updated,admin_task")
                .Annotation("Npgsql:Enum:role_preserve_audit_action", "unknown,blacklist_add,blacklist_remove,enable,disable,applied_roles")
                .Annotation("Npgsql:Enum:role_preserve_audit_applied_role_action", "failure_unknown,success_grant,skipped_role_does_not_exist,skipped_blacklisted,failure_missing_permissions,failure_missing_permissions_hierarchy")
                .OldAnnotation("Npgsql:Enum:discord_snapshot_source", "unknown,member_joined,member_updated,user_updated,user_left,user_banned,user_unbanned,role_created,role_updated,role_deleted,joined_guild,left_guild,guild_updated")
                .OldAnnotation("Npgsql:Enum:role_preserve_audit_action", "unknown,blacklist_add,blacklist_remove,enable,disable,applied_roles")
                .OldAnnotation("Npgsql:Enum:role_preserve_audit_applied_role_action", "failure_unknown,success_grant,skipped_role_does_not_exist,skipped_blacklisted,failure_missing_permissions,failure_missing_permissions_hierarchy");

            migrationBuilder.AddColumn<bool>(
                name: "IsNsfw",
                table: "Cache_GuildChannel",
                type: "boolean",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsSpoilerChannel",
                table: "Cache_GuildChannel",
                type: "boolean",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsNsfw",
                table: "Cache_GuildChannel");

            migrationBuilder.DropColumn(
                name: "IsSpoilerChannel",
                table: "Cache_GuildChannel");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:Enum:discord_snapshot_source", "unknown,member_joined,member_updated,user_updated,user_left,user_banned,user_unbanned,role_created,role_updated,role_deleted,joined_guild,left_guild,guild_updated")
                .Annotation("Npgsql:Enum:role_preserve_audit_action", "unknown,blacklist_add,blacklist_remove,enable,disable,applied_roles")
                .Annotation("Npgsql:Enum:role_preserve_audit_applied_role_action", "failure_unknown,success_grant,skipped_role_does_not_exist,skipped_blacklisted,failure_missing_permissions,failure_missing_permissions_hierarchy")
                .OldAnnotation("Npgsql:Enum:discord_snapshot_source", "unknown,member_joined,member_updated,user_updated,user_left,user_banned,user_unbanned,role_created,role_updated,role_deleted,joined_guild,left_guild,guild_updated,admin_task")
                .OldAnnotation("Npgsql:Enum:role_preserve_audit_action", "unknown,blacklist_add,blacklist_remove,enable,disable,applied_roles")
                .OldAnnotation("Npgsql:Enum:role_preserve_audit_applied_role_action", "failure_unknown,success_grant,skipped_role_does_not_exist,skipped_blacklisted,failure_missing_permissions,failure_missing_permissions_hierarchy");

            migrationBuilder.AddColumn<string>(
                name: "ServerLogGuildGuildId",
                table: "ServerLogChannel",
                type: "character varying(40)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ServerLogChannel_ServerLogGuildGuildId",
                table: "ServerLogChannel",
                column: "ServerLogGuildGuildId");

            migrationBuilder.AddForeignKey(
                name: "FK_ServerLogChannel_ServerLogGuilds_ServerLogGuildGuildId",
                table: "ServerLogChannel",
                column: "ServerLogGuildGuildId",
                principalTable: "ServerLogGuilds",
                principalColumn: "GuildId");
        }
    }
}
