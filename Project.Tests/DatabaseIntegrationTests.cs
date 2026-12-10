using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using Microsoft.Data.SqlClient;
using Project;

namespace Project.Tests
{
    [TestFixture]
    [Category("Integration")]
    public class DatabaseIntegrationTests
    {
        private string _testConnectionString = null!;

        [SetUp]
        public void SetUp()
        {
            string uniqueDbName = $"ClubsDb_Test_{Guid.NewGuid():N}";
            _testConnectionString = $"Server=localhost;Database={uniqueDbName};Trusted_Connection=True;TrustServerCertificate=True;";

            using var db = new AppDbContext(_testConnectionString);
            db.Database.EnsureCreated();
        }

        [TearDown]
        public void TearDown()
        {
            SqlConnection.ClearAllPools();
            using var db = new AppDbContext(_testConnectionString);
            db.Database.EnsureDeleted();
        }

        [Test]
        public void FullEnrollmentWorkflow_SavesAndReadsFromSqlServer()
        {
            ClubCreator creator = new SportClubCreator();
            Club club = creator.CreateClub("Плавание", 5, "10");

            Participant student = new ParticipantBuilder()
                .SetFullName("Козлов Дмитрий")
                .SetBirthDate(DateOnly.FromDateTime(DateTime.Today.AddYears(-14)))
                .SetPhone("+79990001122")
                .Build();

            var clubTarget = new ClubsTableTarget(_testConnectionString);
            var participantTarget = new ParticipantsTableTarget(_testConnectionString);
            var enrollmentTarget = new EnrollmentsTableTarget(_testConnectionString);

            new AddAction<Club>(clubTarget, club).Execute();
            new AddAction<Participant>(participantTarget, student).Execute();

            var savedClub = clubTarget.FetchAll().First(c => c.Name == "[Спорт] Плавание");
            var savedStudent = participantTarget.FetchAll().First(p => p.FullName == "Козлов Дмитрий");

            var chain = new DuplicateEnrollmentHandler(enrollmentTarget);
            chain.SetNext(new CapacityCheckHandler(enrollmentTarget))
                 .SetNext(new AgeCheckHandler(participantTarget));

            Assert.DoesNotThrow(() => chain.Handle(savedClub, savedStudent));

            var enrollment = new Enrollment
            {
                ClubId = savedClub.Id,
                ParticipantId = savedStudent.Id,
                EnrolledAt = DateTime.Now
            };
            new AddAction<Enrollment>(enrollmentTarget, enrollment).Execute();

            using (var verifyDb = new AppDbContext(_testConnectionString))
            {
                var dbEnrollment = verifyDb.Enrollments.FirstOrDefault();
                Assert.That(dbEnrollment, Is.Not.Null);
                Assert.That(dbEnrollment!.ClubId, Is.EqualTo(savedClub.Id));
                Assert.That(dbEnrollment.ParticipantId, Is.EqualTo(savedStudent.Id));
            }
        }
    }
}
