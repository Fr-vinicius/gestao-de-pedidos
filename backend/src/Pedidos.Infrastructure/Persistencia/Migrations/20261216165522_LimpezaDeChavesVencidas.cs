using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Pedidos.Infrastructure.Persistencia.Migrations
{
    /// <inheritdoc />
    public partial class LimpezaDeChavesVencidas : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Escrito à mão, no arquivo ao lado (LimpezaDeChavesVencidas.Manual): o modelo do EF Core não muda.
            CriarLimpezaDasChavesVencidas(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            RemoverLimpezaDasChavesVencidas(migrationBuilder);
        }
    }
}
