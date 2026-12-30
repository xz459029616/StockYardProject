using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StockYard.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// V3：防混料豁免增加独立审批人列。
    /// </summary>
    /// <remarks>
    /// 手写最小迁移，只做一件事：新增 mix_check.approved_by 可空列。
    /// 生产环境不走 EF 迁移（走 database/mix_check_approval.sql 幂等脚本），
    /// 本迁移仅供开发模式 Database:AutoCreate=true 时 Migrate() 使用。
    /// </remarks>
    public partial class AddMixCheckApprovedBy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "approved_by",
                table: "mix_check",
                type: "varchar(64)",
                maxLength: 64,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "approved_by",
                table: "mix_check");
        }
    }
}
