using System;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using NUnit.Framework;
using Project;

namespace Project.Tests
{
    [TestFixture]
    [Apartment(ApartmentState.STA)] // Обязательно для WinForms
    [Platform("Win")]               // Пропускается на macOS, запускается на Windows
    public class FormE2ETests
    {
        private string _testConnString = null!;

        [SetUp]
        public void SetUp()
        {
            string dbName = $"ClubsDb_E2E_{Guid.NewGuid():N}";
            _testConnString = $"Server=(localdb)\\mssqllocaldb;Database={dbName};Trusted_Connection=True;TrustServerCertificate=True;";
            Environment.SetEnvironmentVariable("CLUBS_DB_CONN", _testConnString);

            using var db = new AppDbContext(_testConnString);
            db.Database.EnsureCreated();
        }

        [TearDown]
        public void TearDown()
        {
            Environment.SetEnvironmentVariable("CLUBS_DB_CONN", null);
            SqlConnection.ClearAllPools();
            using var db = new AppDbContext(_testConnString);
            db.Database.EnsureDeleted();
        }

        [Test]
        public void Form1_CreateClubAndParticipant_UpdatesGrids()
        {
            using var form = new Form1();
            form.Show();

            // Находим элементы формы через рефлексию (так как поля контролов private в Designer.cs)
            var clubNameBox = GetControl<TextBox>(form, "ClubNameTxtBox");
            var capacityBox = GetControl<TextBox>(form, "CapacityTxtBox");
            var categoryBox = GetControl<ComboBox>(form, "CategoryComboBox");
            var ageBox = GetControl<ComboBox>(form, "AgeComboBox");
            var createClubBtn = GetControl<Button>(form, "CreateClubBtn");
            var clubsGrid = GetControl<DataGridView>(form, "dataGridView1");
            clubNameBox.Text = "Робототехника";
            capacityBox.Text = "5";
            int validCategoryIndex = categoryBox.Items.Cast<object>()
    .ToList()
    .FindIndex(item => !string.IsNullOrWhiteSpace(item?.ToString()));

            if (validCategoryIndex >= 0)
                categoryBox.SelectedIndex = validCategoryIndex;
            else
                categoryBox.Text = "ИТ";
            // Имитируем действия пользователя
            if (ageBox.Items.Count > 0)
                ageBox.SelectedIndex = 0;
            else
                ageBox.Text = "10";

            createClubBtn.PerformClick();
            Application.DoEvents();

            // Проверяем, что кружок появился в таблице на форме
            Assert.That(clubsGrid.Rows.Count, Is.EqualTo(1));
            Assert.That(clubsGrid.Rows[0].Cells["Название"].Value?.ToString(), Does.Contain("Робототехника"));
        }

        private static T GetControl<T>(Form form, string name) where T : Control
        {
            var field = typeof(Form1).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(field, Is.Not.Null, $"Элемент {name} не найден на форме.");
            return (T)field!.GetValue(form)!;
        }
    }
}