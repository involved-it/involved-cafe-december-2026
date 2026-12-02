using FluentMigrator;

namespace MyToDoList.Infrastructure.Migrations.Migrations;

/// <summary>
/// Creates the schema that matches the EF Core model in MyToDoList.Infrastructure.EFC
/// (see Configurations/ToDoListConfiguration.cs and Configurations/ToDoConfiguration.cs).
/// </summary>
[Migration(202612020001, "Initial create: ToDoLists and ToDos")]
public class M202612020001_InitialCreate : Migration
{
    public override void Up()
    {
        Create.Table("ToDoLists")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey("PK_ToDoLists").Identity()
            .WithColumn("Owner").AsString(256).NotNullable();

        Create.Index("IX_ToDoLists_Owner").OnTable("ToDoLists")
            .OnColumn("Owner").Ascending()
            .WithOptions().Unique();

        Create.Table("ToDos")
            .WithColumn("Id").AsInt32().NotNullable().PrimaryKey("PK_ToDos").Identity()
            .WithColumn("Key").AsGuid().NotNullable()
            .WithColumn("Title").AsString(200).NotNullable()
            .WithColumn("Description").AsString(2000).NotNullable()
            .WithColumn("Position").AsInt32().NotNullable()
            .WithColumn("ToDoListId").AsInt32().NotNullable()
                .ForeignKey("FK_ToDos_ToDoLists_ToDoListId", "ToDoLists", "Id").OnDelete(System.Data.Rule.Cascade);

        Create.Index("IX_ToDos_Key").OnTable("ToDos")
            .OnColumn("Key").Ascending()
            .WithOptions().Unique();

        Create.Index("IX_ToDos_ToDoListId").OnTable("ToDos")
            .OnColumn("ToDoListId").Ascending();
    }

    public override void Down()
    {
        Delete.Table("ToDos");
        Delete.Table("ToDoLists");
    }
}
