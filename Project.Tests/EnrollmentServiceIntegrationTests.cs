using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Project;

namespace Project.Tests;

[TestFixture]
[Platform("Win")]
[Category("Integration")]
public class EnrollmentServiceIntegrationTests
{
    private string _connectionString = null!;

    [SetUp]
    public void SetUp()
    {
        var databaseName = $"ClubsDb_EnrollmentTests_{Guid.NewGuid():N}";
        _connectionString = $"Server=localhost;Database={databaseName};Trusted_Connection=True;TrustServerCertificate=True;";

        using var db = new AppDbContext(_connectionString);
        db.Database.EnsureCreated();
    }

    [TearDown]
    public void TearDown()
    {
        SqlConnection.ClearAllPools();
        using var db = new AppDbContext(_connectionString);
        db.Database.EnsureDeleted();
    }

    [Test]
    public void EnrollParticipant_ValidData_SavesEnrollment()
    {
        var ids = SeedClubAndParticipants(capacity: 2, participantAges: [15]);
        var service = CreateService();

        service.EnrollParticipant(ids.ClubId, ids.ParticipantIds[0]);

        using var verifyDb = new AppDbContext(_connectionString);
        var enrollment = verifyDb.Enrollments.Single();
        Assert.Multiple(() =>
        {
            Assert.That(enrollment.ClubId, Is.EqualTo(ids.ClubId));
            Assert.That(enrollment.ParticipantId, Is.EqualTo(ids.ParticipantIds[0]));
        });
    }
    [Test]
    public void EnrollParticipant_DuplicateEnrollment_ThrowsAndDoesNotAddAnotherRow()
    {
        var ids = SeedClubAndParticipants(capacity: 2, participantAges: [15], enrollFirstParticipant: true);
        var service = CreateService();

        var exception = Assert.Throws<InvalidOperationException>(
            () => service.EnrollParticipant(ids.ClubId, ids.ParticipantIds[0]));

        using var verifyDb = new AppDbContext(_connectionString);
        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Does.Contain("уже записан"));
            Assert.That(verifyDb.Enrollments.Count(), Is.EqualTo(1));
        });
    }
    [Test]
    public void EnrollParticipant_ClubIsFull_ThrowsAndDoesNotAddEnrollment()
    {
        var ids = SeedClubAndParticipants(
            capacity: 1,
            participantAges: [15, 14],
            enrollFirstParticipant: true);
        var service = CreateService();

        var exception = Assert.Throws<InvalidOperationException>(
            () => service.EnrollParticipant(ids.ClubId, ids.ParticipantIds[1]));

        using var verifyDb = new AppDbContext(_connectionString);
        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Does.Contain("свободных мест"));
            Assert.That(verifyDb.Enrollments.Count(), Is.EqualTo(1));
        });
    }
    [Test]
    public void EnrollParticipant_ParticipantYoungerThanMinimumAge_ThrowsAndDoesNotSave()
    {
        var ids = SeedClubAndParticipants(capacity: 2, participantAges: [6], minimumAge: "10");
        var service = CreateService();

        var exception = Assert.Throws<InvalidOperationException>(
            () => service.EnrollParticipant(ids.ClubId, ids.ParticipantIds[0]));

        using var verifyDb = new AppDbContext(_connectionString);
        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Участник младше минимального возраста кружка!"));
            Assert.That(verifyDb.Enrollments, Is.Empty);
        });
    }

    [Test]
    public void EnrollParticipant_ClubDoesNotExist_ThrowsAndDoesNotSave()
    {
        var ids = SeedClubAndParticipants(capacity: 2, participantAges: [15]);
        var service = CreateService();

        var exception = Assert.Throws<InvalidOperationException>(
            () => service.EnrollParticipant(int.MaxValue, ids.ParticipantIds[0]));

        using var verifyDb = new AppDbContext(_connectionString);
        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Кружок не найден."));
            Assert.That(verifyDb.Enrollments, Is.Empty);
        });
    }
    [Test]
    public void EnrollParticipant_ParticipantDoesNotExist_ThrowsAndDoesNotSave()
    {
        var ids = SeedClubAndParticipants(capacity: 2, participantAges: [15]);
        var service = CreateService();

        var exception = Assert.Throws<InvalidOperationException>(
            () => service.EnrollParticipant(ids.ClubId, int.MaxValue));

        using var verifyDb = new AppDbContext(_connectionString);
        Assert.Multiple(() =>
        {
            Assert.That(exception!.Message, Is.EqualTo("Участник не найден."));
            Assert.That(verifyDb.Enrollments, Is.Empty);
        });
    }

    private EnrollmentService CreateService()
    {
        var enrollmentTarget = new EnrollmentsTableTarget(_connectionString);
        var participantTarget = new ParticipantsTableTarget(_connectionString);

        var validationChain = new DuplicateEnrollmentHandler(enrollmentTarget);
        validationChain
            .SetNext(new CapacityCheckHandler(enrollmentTarget))
            .SetNext(new AgeCheckHandler(participantTarget));

        return new EnrollmentService(enrollmentTarget, validationChain, _connectionString);
    }
    private (int ClubId, int[] ParticipantIds) SeedClubAndParticipants(
        int capacity,
        int[] participantAges,
        string minimumAge = "10",
        bool enrollFirstParticipant = false)
    {
        using var db = new AppDbContext(_connectionString);
        var club = new Club("Тестовый кружок", "ИТ", minimumAge, capacity);
        db.Clubs.Add(club);
        string[] names =
    {
        "Анна Иванова",
        "Мария Петрова",
        "Елена Смирнова",
        "Ольга Соколова",
        "Ирина Кузнецова",
        "Наталья Попова"
    };
        var participants = participantAges
            .Select((age, index) => new Participant(
                names[index],
                DateOnly.FromDateTime(DateTime.Today.AddYears(-age)),
                $"+7999000000{index}"))
            .ToArray();

        db.Participants.AddRange(participants);
        db.SaveChanges();

        if (enrollFirstParticipant)
        {
            db.Enrollments.Add(new Enrollment(club.Id, participants[0].Id));
            db.SaveChanges();
        }

        return (club.Id, participants.Select(p => p.Id).ToArray());
    }
}
