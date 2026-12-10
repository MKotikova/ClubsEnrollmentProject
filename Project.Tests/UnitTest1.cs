using System;
using System.Collections.Generic;
using Moq;
using NUnit.Framework;
using Project;
namespace Project.Tests
{
     [TestFixture]
     public class PatternTests
     {
            private Mock<ITableTarget<Club>> _mockClubTable;
            private Mock<ITableTarget<Participant>> _mockParticipantTable;
            private Mock<ITableTarget<Enrollment>> _mockEnrollmentTable;
            [SetUp]
            public void SetUp()
            {
                _mockClubTable = new Mock<ITableTarget<Club>>();
                _mockParticipantTable = new Mock<ITableTarget<Participant>>();
                _mockEnrollmentTable = new Mock<ITableTarget<Enrollment>>();
            }
            // проверка Фабрики
            [Test]
            public void SportClubCreator_CreatesClubWithPrefixAndCategory()
            {
                ClubCreator creator = new SportClubCreator();
                Club club = creator.CreateClub("Хоккей", 20, "10");
                Assert.That(club.Name, Is.EqualTo("[Спорт] Хоккей"));
                Assert.That(club.Category, Is.EqualTo("Спорт"));
                Assert.That(club.MaxCapacity, Is.EqualTo(20));
            }
            // проверка Строителя
            [Test]
            public void ParticipantBuilder_NameContainsDigits_ThrowsArgumentException()
            {
                var builder = new ParticipantBuilder();
                var ex = Assert.Throws<ArgumentException>(() =>
                    builder.SetFullName("Иван123")
                           .SetBirthDate(new DateOnly(2010, 5, 15))
                           .Build()
                );
                Assert.That(ex.Message, Is.EqualTo("ФИО не должно содержать цифры."));
            }
        // проверка Моста
        [Test]
        public void AddActionBridge_CallsInsertRowOnce()
        {
            var club = new Club("Робототехника", "ИТ", "10", 10);
            TableAction<Club> action = new AddAction<Club>(_mockClubTable.Object, club);
            action.Execute();
            _mockClubTable.Verify(t => t.InsertRow(club), Times.Once);
        }

        // проверка Прокси
        [Test]
        public void UniqueParticipantProxy_DuplicateParticipant_ThrowsException()
        {
            var existing = new Participant("Петров Петр", new DateOnly(2011, 1, 1), "+79990000000");
            _mockParticipantTable.Setup(t => t.FetchAll()).Returns(new List<Participant> { existing });

            var proxy = new UniqueParticipantProxy(_mockParticipantTable.Object);
            var duplicate = new Participant("петров петр", new DateOnly(2011, 1, 1), "+79990000000");

            var ex = Assert.Throws<InvalidOperationException>(() => proxy.InsertRow(duplicate));
            Assert.That(ex.Message, Is.EqualTo("Такой участник уже есть в базе данных!"));
            _mockParticipantTable.Verify(t => t.InsertRow(It.IsAny<Participant>()), Times.Never);
        }

        // проверка цепочки обязанностей
        [Test]
        public void CapacityCheckHandler_ClubIsFull_ThrowsException()
        {
            var club = new Club("Шахматы", "Наука", "6+", 1);
            typeof(Club).GetProperty("Id")!.SetValue(club, 1);

            var newStudent = new Participant("Сидоров Иван", new DateOnly(2010, 5, 5), "+79991112233");

            _mockEnrollmentTable.Setup(e => e.FetchAll()).Returns(new List<Enrollment>
    {
        new Enrollment(1, 99) 
    });

            var handler = new CapacityCheckHandler(_mockEnrollmentTable.Object);
            Assert.Throws<InvalidOperationException>(() => handler.Handle(club, newStudent));
            _mockEnrollmentTable.Verify(e => e.FetchAll(), Times.Once);
        }

        [Test]
        public void AgeCheckHandler_ParticipantTooYoung_ThrowsException()
        {
            var club = new Club("Робототехника", "ИТ", "10", 10);
            var child = new Participant(
                "Иванов Ваня Иванович",
                DateOnly.FromDateTime(DateTime.Today.AddYears(-6)),
                "+79994445566"
            );

            _mockParticipantTable.Setup(t => t.FetchAll()).Returns(new List<Participant> { child });
            var handler = new AgeCheckHandler(_mockParticipantTable.Object);

            var ex = Assert.Throws<InvalidOperationException>(() => handler.Handle(club, child));
            Assert.That(ex.Message, Is.EqualTo("Участник младше минимального возраста кружка!"));
            _mockParticipantTable.Verify(t => t.FetchAll(), Times.Once);
        }

        [Test]
        public void AgeCheckHandler_ValidAge_DoesNotThrow()
        {
            // Используем круглые скобки для вызова конструктора (4 аргумента: название, категория, возраст, места)
            var club = new Club("Робототехника", "ИТ", "10", 10);
            var teenager = new Participant("Петров Петр", new DateOnly(2011, 1, 1), "+79990000000");

            _mockParticipantTable.Setup(t => t.FetchAll()).Returns(new List<Participant> { teenager });
            var handler = new AgeCheckHandler(_mockParticipantTable.Object);

            Assert.DoesNotThrow(() => handler.Handle(club, teenager));
            _mockParticipantTable.Verify(t => t.FetchAll(), Times.Once);
        }
    }
}
