using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Clinora.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class FoldedSearchNames : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Search keys are now written without Turkish letters (see TurkishText.FoldForSearch).
            foreach (var table in new[] { "patients", "doctors", "clinic_staff" })
            {
                migrationBuilder.Sql(
                    $"UPDATE {table} SET search_name = translate(search_name, 'ÇĞİÖŞÜÂÎÛ', 'CGIOSUAIU');");
            }
        }


        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // The original letters cannot be recovered from the key; names themselves are unchanged.
        }
    }
}
