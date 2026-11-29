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
                Club club = creator.CreateClub("Хоккей", 20, "10+");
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
                var club = new Club { Id = 1, Name = "Робототехника", MaxCapacity = 10 };
                TableAction<Club> action = new AddAction<Club>(_mockClubTable.Object, club);
                action.Execute();
                _mockClubTable.Verify(t => t.InsertRow(club), Times.Once);
            }
            // проверка Прокси
            [Test]
            public void UniqueParticipantProxy_DuplicateParticipant_ThrowsException()
            {
                var existing = new Participant { FullName = "Петров Петр", Birth_date = new DateOnly(2011, 1, 1) };
                _mockParticipantTable.Setup(t => t.FetchAll()).Returns(new List<Participant> { existing });
                var proxy = new UniqueParticipantProxy(_mockParticipantTable.Object);
                var duplicate = new Participant { FullName = "петров петр", Birth_date = new DateOnly(2011, 1, 1) };
                var ex = Assert.Throws<InvalidOperationException>(() => proxy.InsertRow(duplicate));
                Assert.That(ex.Message, Is.EqualTo("Такой участник уже есть в базе данных!"));
                _mockParticipantTable.Verify(t => t.InsertRow(It.IsAny<Participant>()), Times.Never);
            }
            // проверка цепочки обязанностей
            [Test]
            public void CapacityCheckHandler_ClubIsFull_ThrowsException()
            {
                var club = new Club { Id = 1, Name = "Шахматы", MaxCapacity = 1 };
                var newStudent = new Participant { Id = 2, FullName = "Сидоров Иван" };

                _mockEnrollmentTable.Setup(e => e.FetchAll()).Returns(new List<Enrollment>
            {
                new Enrollment { Id = 1, ClubId = 1, ParticipantId = 99 }
            });

                var handler = new CapacityCheckHandler(_mockEnrollmentTable.Object);
                Assert.Throws<InvalidOperationException>(() => handler.Handle(club, newStudent));
                _mockEnrollmentTable.Verify(e => e.FetchAll(), Times.Once);
            }
            [Test]
            public void AgeCheckHandler_ParticipantTooYoung_ThrowsException() 
            {
                var club = new Club { Id = 1, Name = "Робототехника", Age = "10" };
                var child = new Participant
                {
                    Id = 5,
                    FullName = "Иванов Ваня Иванович",
                    Birth_date = DateOnly.FromDateTime(DateTime.Today.AddYears(-6))
                };

                _mockParticipantTable.Setup(t => t.FetchAll()).Returns(new List<Participant> { child });
                var handler = new AgeCheckHandler(_mockParticipantTable.Object);
                var ex = Assert.Throws<InvalidOperationException>(() => handler.Handle(club, child));
                Assert.That(ex.Message, Is.EqualTo("Участник младше минимального возраста кружка!"));
                _mockParticipantTable.Verify(t => t.FetchAll(), Times.Once);
            }
            [Test]
            public void AgeCheckHandler_ValidAge_DoesNotThrow() 
            {
                var club = new Club { Id = 1, Name = "Робототехника", Age = "10" };
                var teenager = new Participant
                {
                    Id = 6,
                    FullName = "Смирнова Анна",
                    Birth_date = DateOnly.FromDateTime(DateTime.Today.AddYears(-12))
                };
                _mockParticipantTable.Setup(t => t.FetchAll()).Returns(new List<Participant> { teenager });
                var handler = new AgeCheckHandler(_mockParticipantTable.Object);
                Assert.DoesNotThrow(() => handler.Handle(club, teenager));
                _mockParticipantTable.Verify(t => t.FetchAll(), Times.Once);
            }
    }
}
