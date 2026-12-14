using NUnit.Framework;
using Project;

namespace Project.Tests;

[TestFixture]
public class DomainBehaviorTests
{
    [Test]
    public void Club_HasFreePlaces_ReturnsTrueWhenCapacityIsNotReached()
    {
        var club = new Club("Шахматы", "Наука", "6", 10);

        Assert.That(club.HasFreePlaces(9), Is.True);
    }
    [Test]
    public void Club_HasFreePlaces_ReturnsFalseWhenCapacityIsReached()
    {
        var club = new Club("Шахматы", "Наука", "6", 10);

        Assert.That(club.HasFreePlaces(10), Is.False);
    }
    [Test]
    public void Club_IsAgeAllowed_RejectsParticipantBelowMinimumAge()
    {
        var club = new Club("Робототехника", "ИТ", "10", 10);

        Assert.That(club.IsAgeAllowed(9), Is.False);
    }

    [Test]
    public void Club_IsAgeAllowed_AllowsParticipantAtMinimumAge()
    {
        var club = new Club("Робототехника", "ИТ", "10", 10);

        Assert.That(club.IsAgeAllowed(10), Is.True);
    }
    [Test]
    public void Participant_CalculateAge_BeforeBirthdayDoesNotAddYear()
    {
        var participant = new Participant(
            "Иванов Иван",
            new DateOnly(2010, 12, 20),
            "+79990000000");

        Assert.That(participant.CalculateAge(new DateOnly(2026, 12, 14)), Is.EqualTo(15));
    }
    [Test]
    public void Participant_CalculateAge_OnBirthdayAddsYear()
    {
        var participant = new Participant(
            "Иванов Иван",
            new DateOnly(2010, 12, 14),
            "+79990000000");

        Assert.That(participant.CalculateAge(new DateOnly(2026, 12, 14)), Is.EqualTo(16));
    }
    [Test]
    public void Lesson_StoresDateAndDuration()
    {
        var date = new DateOnly(2026, 12, 14);
        var duration = new TimeOnly(1, 30);
        var time = new TimeOnly(15, 30);
        var lesson = new Lesson(1, "Основы программирования", date, duration, time);

        Assert.Multiple(() =>
        {
            Assert.That(lesson.LessonDate, Is.EqualTo(date));
            Assert.That(lesson.Duration, Is.EqualTo(duration));
            Assert.That(lesson.LessonTime, Is.EqualTo(time));
        });
    }

    [Test]
    public void AttendanceRecord_InvalidStatus_ThrowsArgumentException()
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            new AttendanceRecord(1, 1, (AttendanceStatus)999));

        Assert.That(exception!.Message, Does.Contain("Недопустимый статус посещения"));
    }

    [Test]
    public void AttendanceRecord_ChangeStatus_UpdatesStatus()
    {
        var attendance = new AttendanceRecord(1, 1, AttendanceStatus.Present);

        attendance.ChangeStatus(AttendanceStatus.Late);

        Assert.That(attendance.Status, Is.EqualTo(AttendanceStatus.Late));
    }
}