using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Drawing.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;
namespace Project
{
    public partial class Form1 : Form
    {
        private readonly IReadable<Club> _clubReader = new ClubsTableTarget();
        private readonly IReadable<Enrollment> _enrollmentReader = new EnrollmentsTableTarget();
        public Form1()
        {
            InitializeComponent();
            UpdateGrid(new ClubsGridStrategy(), dataGridView1);
            UpdateGrid(new ParticipantsGridStrategy(), dataGridView2);
            UpdateGrid(new LessonsGridStrategy(), dataGridView4);
            LoadClubsToComboBox();
            if (AttClubComboBox.SelectedValue is int selectedClubId)
            {
                LoadLessonsToComboBox(selectedClubId);
                LoadAttParticipantsToComboBox(selectedClubId);
            }
            LoadParticipantsToComboBox();
            if (SelectedClubComboBox.SelectedValue is int firstClubId)
            {
                UpdateGrid(new EnrollmentGridStrategy(firstClubId), dataGridView5);
            }
            if (AttClubComboBox.SelectedValue is int CurClubId && AttLessonComboBox.SelectedValue is int CurLessonId)
            {
                UpdateGrid(new AttendanceGridStrategy(CurClubId, CurLessonId), dataGridView3);
            }
        }
        private void LoadClubsToComboBox() // Загрузка данных о клубах в combobox
        {
            ITableTarget<Club> clubTarget = new ClubsTableTarget();
            var clubs = clubTarget.FetchAll();
            ClubComboBox.DataSource = null;
            ClubComboBox.DisplayMember = "Name";
            ClubComboBox.ValueMember = "Id";
            ClubComboBox.DataSource = clubs;
            SelectedClubComboBox.DataSource = null;
            SelectedClubComboBox.DisplayMember = "Name";
            SelectedClubComboBox.ValueMember = "Id";
            SelectedClubComboBox.DataSource = clubs;
            AttClubComboBox.DataSource = null;
            AttClubComboBox.DisplayMember = "Name";
            AttClubComboBox.ValueMember = "Id";
            AttClubComboBox.DataSource = clubs;
        }
        private void LoadParticipantsToComboBox() // Загрузка данных об участниках в combobox
        {
            ITableTarget<Participant> participantTarget = new ParticipantsTableTarget();
            var participants = participantTarget.FetchAll();
            SelectedParticipComboBox.DataSource = null;
            SelectedParticipComboBox.DisplayMember = "FullName";
            SelectedParticipComboBox.ValueMember = "Id";
            SelectedParticipComboBox.DataSource = participants;
        }
        private void LoadAttParticipantsToComboBox(int clubId) // Загрузка данных об участниках в combobox с фильтром
        {
            ITableTarget<Enrollment> enrollmentTarget = new EnrollmentsTableTarget();
            var participants = enrollmentTarget.FetchAll()
                .Where(e => e.ClubId == clubId)
                .Select(e => e.Participant)
                .ToList();
            AttPersonComboBox.DataSource = null;
            AttPersonComboBox.DisplayMember = "FullName";
            AttPersonComboBox.ValueMember = "Id";
            AttPersonComboBox.DataSource = participants;
        }
        private void LoadLessonsToComboBox(int clubId) // Загрузка данных о занятиях в combobox
        {
            ITableTarget<Lesson> lessonTarget = new LessonsTableTarget();
            var lessons = lessonTarget.FetchAll().Where(e => e.ClubId == clubId).ToList();
            AttLessonComboBox.DataSource = null;
            AttLessonComboBox.DisplayMember = "Topic";
            AttLessonComboBox.ValueMember = "Id";
            AttLessonComboBox.DataSource = lessons;
        }
        private void UpdateCapacityProgressBar(int clubId) // Обновление progressbar
        {
            var club = _clubReader.FetchAll().FirstOrDefault(c => c.Id == clubId);
            if (club == null) return;
            int enrolledCount = _enrollmentReader.FetchAll().Count(e => e.ClubId == clubId);
            CapacityProgressBar.Minimum = 0;
            CapacityProgressBar.Maximum = club.MaxCapacity;
            CapacityProgressBar.Value = Math.Min(enrolledCount, club.MaxCapacity);
            CapacityLabel.Text = $"Занято: {enrolledCount} из {club.MaxCapacity} (Свободно: {club.MaxCapacity - enrolledCount})";
        }
        private void CreateClubBtn_Click(object sender, EventArgs e) //Кнопка добавления кружка
        {
            string name = ClubNameTxtBox.Text;
            string capacity = CapacityTxtBox.Text;
            try
            {
                int.Parse(capacity);
            }
            catch
            {
                MessageBox.Show("Количество мест должно содержать только числа!", "Ошибка ввода");
                return;
            }
            string category = CategoryComboBox.Text;
            string age = AgeComboBox.Text;
            if (string.IsNullOrEmpty(name))
            {
                MessageBox.Show("Введите название кружка!", "Ошибка ввода");
                return;
            }
            if (string.IsNullOrEmpty(age))
            {
                MessageBox.Show("Введите возраст для участников!", "Ошибка ввода");
                return;
            }
            if (string.IsNullOrEmpty(capacity))
            {
                MessageBox.Show("Укажите количество мест!", "Ошибка ввода");
                return;
            }
            if (string.IsNullOrEmpty(category))
            {
                MessageBox.Show("Укажите категорию кружка!", "Ошибка ввода");
                return;
            }
            ClubCreator creator;
            if (category == "Спорт")
            {
                creator = new SportClubCreator();
            }
            else if (category == "ИТ")
            {
                creator = new TechClubCreator();
            }
            else
            {
                creator = new GeneralClubCreator();
            }
            Club newClub = creator.CreateClub(name, int.Parse(capacity), age);
            ITableTarget<Club> table = new ClubsTableTarget();
            TableAction<Club> action = new AddAction<Club>(table, newClub);
            action.Execute();
            UpdateGrid(new ClubsGridStrategy(), dataGridView1);
            LoadClubsToComboBox();
            InfoTextBox.Text = $"Кружок {name} добавлен!";
        }
        private void UpdateGrid(IGridRefreshStrategy strategy, DataGridView targetGrid) // использование стратегии - обновление datagridview
        {
            strategy.Refresh(targetGrid);
        }
        private void DelClubBtn_Click(object sender, EventArgs e) // кнопка удаления кружка
        {
            if (dataGridView1.CurrentRow == null)
            {
                MessageBox.Show("Выберите кружок для удаления.");
                return;
            }
            int selectedId = Convert.ToInt32(dataGridView1.CurrentRow.Cells["ID"].Value);
            var result = MessageBox.Show("Вы уверены, что хотите удалить выбранный кружок?",
                                         "Подтверждение",
                                         MessageBoxButtons.YesNo,
                                         MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                // 4. Наводим мост: Действие "Удалить" + Таблица "Кружки"
                ITableTarget<Club> table = new ClubsTableTarget();
                TableAction<Club> action = new DeleteAction<Club>(table, selectedId);
                action.Execute();
                // 5. Обновляем таблицу на экране через вашу Стратегию
                string name = Convert.ToString(dataGridView1.CurrentRow.Cells["Название"].Value);
                InfoTextBox.Text = $"Кружок {name} удален!";
                UpdateGrid(new ClubsGridStrategy(), dataGridView1);
                LoadClubsToComboBox();
            }
        }
        private void AddParticipant_Click(object sender, EventArgs e) // кнопка добавления участника
        {
            try
            {
                Participant newParticipant = new ParticipantBuilder()
                .SetFullName(FullNameTxtBox.Text)
                .SetBirthDate(DateOnly.FromDateTime(BirthDatePicker.Value))
                .SetPhone(PhoneTxtBox.Text)
                .Build();
                ITableTarget<Participant> table = new UniqueParticipantProxy(new ParticipantsTableTarget());
                TableAction<Participant> action = new AddAction<Participant>(table, newParticipant);
                action.Execute();
                InfoTextBox.Text = $"Участник {FullNameTxtBox.Text} добавлен!";
                FullNameTxtBox.Clear();
                PhoneTxtBox.Clear();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка ввода", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            UpdateGrid(new ParticipantsGridStrategy(), dataGridView2);
            LoadParticipantsToComboBox();
        }
        private void FullNameTxtBox_KeyPress(object sender, KeyPressEventArgs e) // запрет на использование цифр в ФИО участника
        {
            if (char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }
        private void DelParticipantBttn_Click(object sender, EventArgs e) // кнопка удаления участника
        {
            if (dataGridView2.CurrentRow == null)
            {
                MessageBox.Show("Выберите участника для удаления.");
                return;
            }
            int selectedId = Convert.ToInt32(dataGridView2.CurrentRow.Cells["ID"].Value);
            var result = MessageBox.Show("Вы уверены, что хотите удалить выбранного участника?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                ITableTarget<Participant> table = new ParticipantsTableTarget();
                TableAction<Participant> action = new DeleteAction<Participant>(table, selectedId);
                action.Execute();
                string name = Convert.ToString(dataGridView2.CurrentRow.Cells["ФИО"].Value);
                InfoTextBox.Text = $"Участник {name} удален!";
                UpdateGrid(new ParticipantsGridStrategy(), dataGridView2);
                LoadParticipantsToComboBox();
            }
        }
        private void AddLessonBtn_Click(object sender, EventArgs e) // кнопка добавления занятия
        {
            DateOnly dateTime = DateOnly.FromDateTime(LessonDatePicker.Value);
            TimeOnly duration = TimeOnly.FromDateTime(DurationTimePicker.Value);
            TimeOnly lessonTime = TimeOnly.FromDateTime(LessonTimePicker.Value);
            if (dateTime < DateOnly.FromDateTime(DateTime.Now))
            {
                MessageBox.Show("Время и дата занятия выставлены неправильно!", "Ошибка ввода");
                return;
            }
            if (string.IsNullOrWhiteSpace(TopicTxtBox.Text))
            {
                MessageBox.Show("Введите тему занятия!", "Ошибка ввода");
                return;
            }
            if (ClubComboBox.SelectedValue is not int clubId)
            {
                MessageBox.Show("Укажите, к каком кружку относится", "Ошибка ввода");
                return;
            }
            var newLesson = new Lesson(clubId, TopicTxtBox.Text, dateTime, duration, lessonTime);
            ITableTarget<Lesson> table = new LessonsTableTarget();
            TableAction<Lesson> action = new AddAction<Lesson>(table, newLesson);
            action.Execute();
            UpdateGrid(new LessonsGridStrategy(), dataGridView4);
            if (AttClubComboBox.SelectedValue is int selectedClubId)
            {
                LoadLessonsToComboBox(selectedClubId);
            }
            InfoTextBox.Text = $"Занятие {TopicTxtBox.Text.Trim()} запланировано!";
        }
        private void DelLessonBtn_Click(object sender, EventArgs e) // кнопка удаления занятия
        {
            int selectedId = Convert.ToInt32(dataGridView4.CurrentRow.Cells["ID"].Value);
            var result = MessageBox.Show("Вы уверены, что хотите отменить занятие?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                ITableTarget<Lesson> table = new LessonsTableTarget();
                TableAction<Lesson> action = new DeleteAction<Lesson>(table, selectedId);
                action.Execute();
                string topic = Convert.ToString(dataGridView4.CurrentRow.Cells["Тема"].Value);
                InfoTextBox.Text = $"Занятие {topic} отменено!";
                UpdateGrid(new LessonsGridStrategy(), dataGridView4);
            }
        }
        private void EnrollBtn_Click(object sender, EventArgs e) // кнопка зачисления участника в кружок
        {
            if (SelectedClubComboBox.SelectedValue is not int clubId || SelectedParticipComboBox.SelectedValue is not int participantId)
            {
                MessageBox.Show("Выберите кружок и участника!", "Внимание", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {

                var service = new EnrollmentService();
                service.EnrollParticipant(clubId, participantId);

                UpdateGrid(new EnrollmentGridStrategy(clubId), dataGridView5);
                UpdateCapacityProgressBar(clubId);
                InfoTextBox.Text = "Участник успешно зачислен!";
                MessageBox.Show(
                    "Участник успешно зачислен!",
                    "Успех",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Зачисление невозможно", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        private void SelectedClubComboBox_SelectedIndexChanged(object sender, EventArgs e) // действия при изменеии выбранного клуба во вкладке записи на кружки
        {
            if (SelectedClubComboBox.SelectedValue is int selectedClubId)
            {
                UpdateGrid(new EnrollmentGridStrategy(selectedClubId), dataGridView5);
                UpdateCapacityProgressBar(selectedClubId);
            }
        }
        private void ExcludeBtn_Click(object sender, EventArgs e) // кнопка отчисления из кружка
        {
            int selectedId = Convert.ToInt32(dataGridView5.CurrentRow.Cells["ID"].Value);
            string name = Convert.ToString(dataGridView5.CurrentRow.Cells["Участник"].Value);
            var result = MessageBox.Show($"Вы уверены, что хотите исключить участника {name}?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                ITableTarget<Enrollment> table = new EnrollmentsTableTarget();
                TableAction<Enrollment> action = new DeleteAction<Enrollment>(table, selectedId);
                action.Execute();
                InfoTextBox.Text = $"Участник {name} исключен!";
                if (SelectedClubComboBox.SelectedValue is int selectedClubId)
                {
                    UpdateGrid(new EnrollmentGridStrategy(selectedClubId), dataGridView5);
                    UpdateCapacityProgressBar(selectedClubId);
                    LoadAttParticipantsToComboBox(selectedClubId);
                }
            }
        }

        private void AttSaveBtn_Click(object sender, EventArgs e) // кнопка сохранения ведомости о посещении 
        {
            if (AttClubComboBox.SelectedValue is not int clubId ||
        AttLessonComboBox.SelectedValue is not int lessonId ||
        AttPersonComboBox.SelectedValue is not int participantId)
            {
                InfoTextBox.Text = "Выберите кружок, занятие и участника!";
                return;
            }

            try
            {
                AttendanceStatus parsedStatus = AttStatusComboBox.Text switch
                {
                    "Присутствовал" => AttendanceStatus.Present,
                    "Отсутствовал" => AttendanceStatus.Absent,     
                    "Опоздал" => AttendanceStatus.Late,
                    _ => throw new InvalidOperationException("Выберите корректный статус посещения!")
                };

                var newAttRecord = new AttendanceRecord(lessonId, participantId, parsedStatus);
                newAttRecord.ChangeStatus(parsedStatus);

                ITableTarget<AttendanceRecord> table = new AttendanceTableTarget();
                TableAction<AttendanceRecord> action = new AddAction<AttendanceRecord>(table, newAttRecord);
                action.Execute();

                UpdateGrid(new AttendanceGridStrategy(clubId, lessonId), dataGridView3);
                InfoTextBox.Text = "Запись о посещении успешно сохранена!";
            }
            catch (Exception ex)
            {
                InfoTextBox.Text = $"Ошибка: {ex.Message}";
            }
        }
        private void AttClubComboBox_SelectedIndexChanged(object sender, EventArgs e) // действия при изменеии выбранного клуба во вкладке ведомости о посещении
        {
            if (AttClubComboBox.SelectedValue is int selectedClubId)
            {
                LoadLessonsToComboBox(selectedClubId);
                LoadAttParticipantsToComboBox(selectedClubId);
                if (AttLessonComboBox.SelectedValue is int curLessonId)
                {
                    UpdateGrid(new AttendanceGridStrategy(selectedClubId, curLessonId), dataGridView3);
                }
                else
                {
                    dataGridView3.DataSource = null;
                    dataGridView3.Columns.Clear();
                }
            }
        }
        private void AttLessonComboBox_SelectedIndexChanged(object sender, EventArgs e) // действия при изменеии выбранного занятия во вкладке ведомости о посещении
        {
            if (AttClubComboBox.SelectedValue is int selectedClubId &&
                AttLessonComboBox.SelectedValue is int curLessonId)
            {
                UpdateGrid(new AttendanceGridStrategy(selectedClubId, curLessonId), dataGridView3);
            }
        }
        private void AttDelBtn_Click(object sender, EventArgs e) // кнопка удаления записи о посещении
        {
            int selectedId = Convert.ToInt32(dataGridView3.CurrentRow.Cells["ID"].Value);
            int lessonId = (int)AttLessonComboBox.SelectedValue;
            var result = MessageBox.Show($"Вы уверены, что хотите удалить запись?", "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (result == DialogResult.Yes)
            {
                ITableTarget<AttendanceRecord> table = new AttendanceTableTarget();
                TableAction<AttendanceRecord> action = new DeleteAction<AttendanceRecord>(table, selectedId);
                action.Execute();
                InfoTextBox.Text = $"Запись удалена!";
                if (AttClubComboBox.SelectedValue is int selectedClubId)
                {
                    UpdateGrid(new AttendanceGridStrategy(selectedClubId, lessonId), dataGridView3);
                }
            }
        }
    }
    public class EnrollmentService
    {
        private readonly IInsertable<Enrollment> _enrollmentInserter;
        private readonly EnrollmentHandler _validationChain;
        private readonly string? _connString;
        public EnrollmentService(string? connString = null)
            : this(
                new EnrollmentsTableTarget(connString),
                BuildDefaultChain(connString),
                connString)
        {
        }
        public EnrollmentService(
            IInsertable<Enrollment> enrollmentInserter,
            EnrollmentHandler validationChain,
            string? connString = null)
        {
            _enrollmentInserter = enrollmentInserter;
            _validationChain = validationChain;
            _connString = connString;
        }
        private static EnrollmentHandler BuildDefaultChain(string? connString)
        {
            var enrollmentTarget = new EnrollmentsTableTarget(connString);
            var participantTarget = new ParticipantsTableTarget(connString);

            var chain = new DuplicateEnrollmentHandler(enrollmentTarget);
            chain.SetNext(new CapacityCheckHandler(enrollmentTarget))
                 .SetNext(new AgeCheckHandler(participantTarget));

            return chain;
        }
        public void EnrollParticipant(int clubId, int participantId)
        {
            using var db = _connString == null ? new AppDbContext() : new AppDbContext(_connString);
            using var transaction = db.Database.BeginTransaction(System.Data.IsolationLevel.Serializable);

            var club = db.Clubs.Find(clubId) ?? throw new InvalidOperationException("Кружок не найден.");
            var participant = db.Participants.Find(participantId) ?? throw new InvalidOperationException("Участник не найден.");
            _validationChain.Handle(club, participant);

            var enrollment = new Enrollment(clubId, participantId);
            new AddAction<Enrollment>(_enrollmentInserter, enrollment).Execute();

            transaction.Commit();
        }
    }
    public class UniqueParticipantProxy : ITableTarget<Participant> // проверка на дубликата-участника
    {
        private readonly ITableTarget<Participant> _realTarget;
        public UniqueParticipantProxy(ITableTarget<Participant> realTarget)
        {
            _realTarget = realTarget;
        }
        public void InsertRow(Participant item)
        {
            bool exists = _realTarget.FetchAll().Any(p =>
                p.FullName.Equals(item.FullName, StringComparison.OrdinalIgnoreCase) &&
                p.Birth_date == item.Birth_date);
            if (exists)
                throw new InvalidOperationException("Такой участник уже есть в базе данных!");
            _realTarget.InsertRow(item);
        }
        public void DeleteRow(int id) => _realTarget.DeleteRow(id);
        public List<Participant> FetchAll() => _realTarget.FetchAll();
    }
    [Table("clubs")]
    public class Club
    {
        [Key]
        [Column("id")]
        public int Id { get; private set; }

        [Required]
        [Column("name")]
        public string Name { get; private set; } = string.Empty;

        [Column("category")]
        public string Category { get; private set; } = string.Empty;

        [Column("age_group")]
        public string Age { get; private set; } = string.Empty;

        [Column("max_capacity")]
        public int MaxCapacity { get; private set; }
        private readonly List<Lesson> _lessons = new();
        private readonly List<Enrollment> _enrollments = new();
        public IReadOnlyCollection<Lesson> Lessons => _lessons.AsReadOnly();
        public IReadOnlyCollection<Enrollment> Enrollments => _enrollments.AsReadOnly();
        private Club() { }
        public Club(string name, string category, string age, int maxCapacity)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Название кружка не может быть пустым.");
            if (maxCapacity <= 0)
                throw new ArgumentException("Вместимость кружка должна быть больше нуля.");

            Name = name.Trim();
            Category = category;
            Age = age;
            MaxCapacity = maxCapacity;
        }
        public bool IsAgeAllowed(int participantAge)
        {
            string cleanAge = Age.Replace("+", "").Trim();
            return !int.TryParse(cleanAge, out int minAge) || participantAge >= minAge;
        }

        public bool HasFreePlaces(int currentEnrolledCount) => currentEnrolledCount < MaxCapacity;
    }
    [Table("lessons")]
    public class Lesson
    {
        [Key]
        [Column("id")]
        public int Id { get; private set; }

        [Column("club_id")]
        public int ClubId { get; private set; }
        public Club Club { get; private set; } = null!;

        [Required]
        [Column("topic")]
        public string Topic { get; private set; } = string.Empty;

        [Column("lesson_date")]
        public DateOnly LessonDate { get; private set; }
        [Column("lesson_time")]
        public TimeOnly LessonTime { get; private set; }
        [Column("duration")]
        public TimeOnly Duration { get; private set; }

        private readonly List<AttendanceRecord> _attendanceRecords = new();
        public IReadOnlyCollection<AttendanceRecord> AttendanceRecords => _attendanceRecords.AsReadOnly();
        private Lesson() { } 
        public Lesson(int clubId, string topic, DateOnly lessonDate, TimeOnly duration, TimeOnly lessonTime)
        {
            if (clubId <= 0)
                throw new ArgumentException("Некорректный ID кружка.");
            if (string.IsNullOrWhiteSpace(topic))
                throw new ArgumentException("Тема занятия не может быть пустой.");

            ClubId = clubId;
            Topic = topic.Trim();
            LessonDate = lessonDate;
            Duration = duration;
            LessonTime = lessonTime;
        }
    }
    public enum AttendanceStatus
    {
        Present, // Присутствовал
        Absent,  // Отсутствовал
        Late     // Опоздал
    }
    [Table("participants")]
    public class Participant
    {
        [Key]
        [Column("id")]
        public int Id { get; private set; }

        [Required]
        [Column("full_name")]
        public string FullName { get; private set; } = string.Empty;

        [Column("birth_date")]
        public DateOnly Birth_date { get; private set; }

        [Column("phone")]
        public string Phone { get; private set; } = string.Empty;

        private readonly List<Enrollment> _enrollments = new();
        private readonly List<AttendanceRecord> _attendanceRecords = new();

        public IReadOnlyCollection<Enrollment> Enrollments => _enrollments.AsReadOnly();
        public IReadOnlyCollection<AttendanceRecord> AttendanceRecords => _attendanceRecords.AsReadOnly();

        private Participant() { }

        public Participant(string fullName, DateOnly birthDate, string phone)
        {
            if (string.IsNullOrWhiteSpace(fullName))
                throw new ArgumentException("ФИО не может быть пустым.");
            if (fullName.Any(char.IsDigit))
                throw new ArgumentException("ФИО не должно содержать цифры.");
            if (birthDate > DateOnly.FromDateTime(DateTime.Today))
                throw new ArgumentException("Дата рождения не может быть в будущем.");

            FullName = fullName.Trim();
            Birth_date = birthDate;
            Phone = string.IsNullOrWhiteSpace(phone) ? "Не указан" : phone.Trim();
        }

        public int CalculateAge(DateOnly? onDate = null)
        {
            var today = onDate ?? DateOnly.FromDateTime(DateTime.Today);
            int age = today.Year - Birth_date.Year;
            if (Birth_date > today.AddYears(-age)) age--;
            return age;
        }
    }
    [Table("enrollments")]
    public class Enrollment
    {
        [Key]
        [Column("id")]
        public int Id { get; private set; }

        [Column("club_id")]
        public int ClubId { get; private set; }
        public Club Club { get; private set; } = null!;

        [Column("participant_id")]
        public int ParticipantId { get; private set; }
        public Participant Participant { get; private set; } = null!;

        [Column("enrolled_at")]
        public DateTime EnrolledAt { get; private set; }

        private Enrollment() { }

        public Enrollment(int clubId, int participantId, DateTime? enrolledAt = null)
        {
            if (clubId <= 0 || participantId <= 0)
                throw new ArgumentException("Некорректные данные для зачисления.");

            ClubId = clubId;
            ParticipantId = participantId;
            EnrolledAt = enrolledAt ?? DateTime.Now;
        }
    }
    [Table("attendance_records")]
    public class AttendanceRecord
    {
        [Key]
        [Column("id")]
        public int Id { get; private set; }

        [Column("lesson_id")]
        public int LessonId { get; private set; }
        public Lesson Lesson { get; private set; } = null!;

        [Column("participant_id")]
        public int ParticipantId { get; private set; }
        public Participant Participant { get; private set; } = null!;

        [Column("status")]
        public AttendanceStatus Status { get; private set; } = AttendanceStatus.Present;

        private AttendanceRecord() { }

        public AttendanceRecord(int lessonId, int participantId, AttendanceStatus status = AttendanceStatus.Present)
        {
            if (lessonId <= 0 || participantId <= 0)
                throw new ArgumentException("Некорректные данные для отметки посещения.");

            LessonId = lessonId;
            ParticipantId = participantId;
            ChangeStatus(status);
        }

        public void ChangeStatus(AttendanceStatus newStatus)
        {
            if (!Enum.IsDefined(typeof(AttendanceStatus), newStatus))
                throw new ArgumentException("Недопустимый статус посещения.");

            Status = newStatus;
        }
    }
    public class AppDbContext : DbContext // база данных
    {
        private readonly string _connectionString;
        public AppDbContext()
        {
            _connectionString = Environment.GetEnvironmentVariable("CLUBS_DB_CONN")
                ?? "Server=localhost;Database=ClubsDb;Trusted_Connection=True;TrustServerCertificate=True;";
        }
        public AppDbContext(string customConnectionString)
        {
            _connectionString = customConnectionString;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.UseSqlServer(_connectionString);
        }
        public DbSet<Club> Clubs { get; set; }
        public DbSet<Participant> Participants { get; set; }
        public DbSet<Lesson> Lessons { get; set; }
        public DbSet<AttendanceRecord> AttendanceRecords { get; set; }
        public DbSet<Enrollment> Enrollments { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<AttendanceRecord>()
                .HasOne(a => a.Participant)
                .WithMany(p => p.AttendanceRecords)
                .HasForeignKey(a => a.ParticipantId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Enrollment>()
                .HasOne(e => e.Participant)
                .WithMany(p => p.Enrollments)
                .HasForeignKey(e => e.ParticipantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
    public abstract class ClubCreator //фабрика создания кружков разных категорий
    {
        public abstract Club CreateClub(string name, int capacity, string ageGroup);
    }
    public class SportClubCreator : ClubCreator // спортивный кружок
    {
        public override Club CreateClub(string name, int capacity, string age)
        {
            return new Club($"[Спорт] {name}", "Спорт", age, capacity);
        }
    }
    public class TechClubCreator : ClubCreator // технический кружок
    {
        public override Club CreateClub(string name, int capacity, string age)
        {
            return new Club($"[IT] {name}", "IT", age, capacity);
        }
    }
    public class GeneralClubCreator : ClubCreator // кружок "прочее"
    {
        public override Club CreateClub(string name, int capacity, string age)
        {
            return new Club($"[Прочее] {name}", "Прочее", age, capacity);
        }
    }
    public interface IInsertable<T> { void InsertRow(T item); } //интерфейс добавления строки в таблицу
    public interface IDeletable { void DeleteRow(int id); } //интерфейс удаления строки из таблицы
    public interface IReadable<T> { List<T> FetchAll(); } //интерфейс чтения строки из таблицы

    public abstract class TableAction<T> where T : class
    {
        public abstract void Execute();
    }
    public class AddAction<T> : TableAction<T> where T : class // добавление записи в выбранную таблицу
    {
        private readonly IInsertable<T> _target;
        private readonly T _newItem;

        public AddAction(IInsertable<T> target, T newItem)
        {
            _target = target;
            _newItem = newItem;
        }

        public override void Execute() => _target.InsertRow(_newItem);
    }
    public class DeleteAction<T> : TableAction<T> where T : class // Удаление записи из выбранной таблицы
    {
        private readonly IDeletable _target;
        private readonly int _idToDelete;
        public DeleteAction(IDeletable target, int idToDelete)
        {
            _target = target;
            _idToDelete = idToDelete;
        }
        public override void Execute() => _target.DeleteRow(_idToDelete);
    }
    public interface ITableTarget<T> : IInsertable<T>, IDeletable, IReadable<T> where T : class { }
    public class ClubsTableTarget : ITableTarget<Club> // таблица Кружки
    {
        private readonly string? _connString;
        public ClubsTableTarget(string? connString = null) => _connString = connString;
        private AppDbContext CreateContext() =>
            _connString == null ? new AppDbContext() : new AppDbContext(_connString);

        public void InsertRow(Club item)
        {
            using var db = CreateContext();
            db.Clubs.Add(item);
            db.SaveChanges();
        }

        public void DeleteRow(int id)
        {
            using var db = CreateContext();
            var club = db.Clubs.Find(id);
            if (club != null) { db.Clubs.Remove(club); db.SaveChanges(); }
        }

        public List<Club> FetchAll()
        {
            using var db = CreateContext();
            return db.Clubs.ToList();
        }
    }
    public class ParticipantsTableTarget : ITableTarget<Participant> // таблица Участники
    {
        private readonly string? _connString;
        public ParticipantsTableTarget(string? connString = null) => _connString = connString;
        private AppDbContext CreateContext() =>
            _connString == null ? new AppDbContext() : new AppDbContext(_connString);
        public void InsertRow(Participant item)
        {
            using var db = CreateContext();
            db.Participants.Add(item);
            db.SaveChanges();
        }
        public void DeleteRow(int id)
        {
            using var db = CreateContext();
            var p = db.Participants.Find(id);
            if (p != null) { db.Participants.Remove(p); db.SaveChanges(); }
        }
        public List<Participant> FetchAll()
        {
            using var db = CreateContext();
            return db.Participants.ToList();
        }
    }
    public class LessonsTableTarget : ITableTarget<Lesson> // таблица Занятия
    {
        private readonly string? _connString;
        public LessonsTableTarget(string? connString = null) => _connString = connString;
        private AppDbContext CreateContext() =>
            _connString == null ? new AppDbContext() : new AppDbContext(_connString);
        public void InsertRow(Lesson item)
        {
            using var db = CreateContext();
            db.Lessons.Add(item);
            db.SaveChanges();
        }
        public void DeleteRow(int id)
        {
            using var db = CreateContext();
            var p = db.Lessons.Find(id);
            if (p != null) { db.Lessons.Remove(p); db.SaveChanges(); }
        }
        public List<Lesson> FetchAll()
        {
            using var db = CreateContext();
            return db.Lessons.ToList();
        }
    }
    public class EnrollmentsTableTarget : ITableTarget<Enrollment> // таблица Запись на кружки
    {
        private readonly string? _connString;
        public EnrollmentsTableTarget(string? connString = null)
        {
            _connString = connString;
        }
        private AppDbContext CreateContext() =>
            _connString == null ? new AppDbContext() : new AppDbContext(_connString);
        public void InsertRow(Enrollment item)
        {
            using var db = CreateContext();
            db.Enrollments.Add(item);
            db.SaveChanges();
        }
        public void DeleteRow(int id)
        {
            using var db = CreateContext();
            var p = db.Enrollments.Find(id);
            if (p != null) { db.Enrollments.Remove(p); db.SaveChanges(); }
        }
        public List<Enrollment> FetchAll()
        {
            using var db = CreateContext();
            return db.Enrollments
                .Include(e => e.Participant)
                .Include(e => e.Club)
                .ToList();
        }
    }
    public class AttendanceTableTarget : ITableTarget<AttendanceRecord> // таблица Ведомость о посещениях
    {
        private readonly string? _connString;
        public AttendanceTableTarget(string? connString = null) => _connString = connString;
        private AppDbContext CreateContext() =>
            _connString == null ? new AppDbContext() : new AppDbContext(_connString);
        public void InsertRow(AttendanceRecord item)
        {
            using var db = CreateContext();
            db.AttendanceRecords.Add(item);
            db.SaveChanges();
        }
        public void DeleteRow(int id)
        {
            using var db = CreateContext();
            var p = db.AttendanceRecords.Find(id);
            if (p != null) { db.AttendanceRecords.Remove(p); db.SaveChanges(); }
        }
        public List<AttendanceRecord> FetchAll()
        {
            using var db = CreateContext();
            return db.AttendanceRecords
                .Include(e => e.Participant)
                .Include(e => e.Lesson)
                .ToList();
        }
    }
    public interface IGridRefreshStrategy // Стратегия обновления datagridview
    {
        void Refresh(DataGridView grid);
    }
    public class ClubsGridStrategy : IGridRefreshStrategy // обновление datagridview кружки
    {
        private readonly ITableTarget<Club> _target = new ClubsTableTarget();

        public void Refresh(DataGridView grid)
        {
            grid.Columns.Clear();
            grid.AutoGenerateColumns = true;
            grid.DataSource = _target.FetchAll()
                .Select(c => new
                {
                    ID = c.Id,
                    Название = c.Name,
                    Категория = c.Category,
                    Возраст = c.Age,
                    Мест = c.MaxCapacity
                })
                .ToList();
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns["ID"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID"].Width = 45;
            grid.Columns["Возраст"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["Возраст"].Width = 85;
            grid.Columns["Мест"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["Мест"].Width = 85;
        }
    }
    public class ParticipantsGridStrategy : IGridRefreshStrategy // обновление datagridview участники
    {
        private readonly ITableTarget<Participant> _target = new ParticipantsTableTarget();
        public void Refresh(DataGridView grid)
        {
            grid.Columns.Clear();
            grid.AutoGenerateColumns = true;
            grid.DataSource = _target.FetchAll()
                .Select(p => new
                {
                    ID = p.Id,
                    ФИО = p.FullName,
                    Телефон = p.Phone,
                    Дата_Рождения = p.Birth_date
                })
                .ToList();
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns["ID"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID"].Width = 45;
            grid.Columns["Дата_Рождения"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["Дата_Рождения"].Width = 140;
        }
    }
    public class LessonsGridStrategy : IGridRefreshStrategy // обновление datagridview занятия
    {
        private readonly ITableTarget<Lesson> _target = new LessonsTableTarget();
        public void Refresh(DataGridView grid)
        {
            grid.Columns.Clear();
            grid.AutoGenerateColumns = true;
            grid.DataSource = _target.FetchAll()
                .Select(p => new
                {
                    ID = p.Id,
                    Тема = p.Topic,
                    Продолжительность = p.Duration,
                    Дата_Проведения = p.LessonDate,
                    ID_Кружка = p.ClubId
                })
                .ToList();
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns["ID"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID"].Width = 45;
            grid.Columns["ID_Кружка"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID_Кружка"].Width = 120;
        }
    }
    public class EnrollmentGridStrategy : IGridRefreshStrategy // обновление datagridview запись на кружки
    {
        private readonly ITableTarget<Enrollment> _target = new EnrollmentsTableTarget();
        private readonly int _clubId;
        public EnrollmentGridStrategy(int clubId)
        {
            _clubId = clubId;
        }
        public void Refresh(DataGridView grid)
        {
            grid.Columns.Clear();
            grid.AutoGenerateColumns = true;
            grid.DataSource = null;
            var filteredList = _target.FetchAll()
                .Where(e => e.ClubId == _clubId)
                .Select(p => new
                {
                    ID = p.Id,
                    ID_Кружка = p.ClubId,
                    Название_кружка = p.Club.Name,
                    Id_Участника = p.ParticipantId,
                    Участник = p.Participant.FullName,
                    Дата_Зачисления = p.EnrolledAt
                })
                .ToList();
            grid.DataSource = filteredList;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns["ID"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID"].Width = 45;
            grid.Columns["ID_Кружка"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID_Кружка"].Width = 120;
        }
    }
    public class AttendanceGridStrategy : IGridRefreshStrategy // обновление datagridview ведомость посещений
    {
        private readonly ITableTarget<AttendanceRecord> _target = new AttendanceTableTarget();
        private readonly int _lessonId;
        private readonly int _clubId;
        public AttendanceGridStrategy(int clubId, int lessonId)
        {
            _lessonId = lessonId;
            _clubId = clubId;
        }
        public void Refresh(DataGridView grid)
        {
            grid.Columns.Clear();
            grid.AutoGenerateColumns = true;
            grid.DataSource = null;
            var filteredList = _target.FetchAll()
                .Where(e => e.LessonId == _lessonId && e.Lesson.ClubId == _clubId)
                .Select(p => new
                {
                    ID = p.Id,
                    ID_Занятия = p.LessonId,
                    Тема_Занятия = p.Lesson.Topic,
                    Id_Участника = p.ParticipantId,
                    Участник = p.Participant.FullName,
                    Статус = p.Status switch
                    {
                        AttendanceStatus.Present => "Присутствовал",
                        AttendanceStatus.Absent => "Отсутствовал",
                        _ => "Опоздал"
                    }
                })
                .ToList();
            grid.DataSource = filteredList;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns["ID"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID"].Width = 45;
            grid.Columns["ID_Занятия"].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            grid.Columns["ID_Занятия"].Width = 100;
        }
    }
    public class ParticipantBuilder
    {
        private string _fullName = string.Empty;
        private DateOnly _birthDate;
        private string _phone = string.Empty;

        public ParticipantBuilder SetFullName(string fullName)
        {
            _fullName = fullName;
            return this;
        }

        public ParticipantBuilder SetBirthDate(DateOnly birthDate)
        {
            _birthDate = birthDate;
            return this;
        }

        public ParticipantBuilder SetPhone(string? phone)
        {
            _phone = phone ?? string.Empty;
            return this;
        }

        public Participant Build()
        {
            return new Participant(_fullName, _birthDate, _phone);
        }
    }
    public abstract class EnrollmentHandler // проверка при зачислении
    {
        protected EnrollmentHandler? _nextHandler;
        public EnrollmentHandler SetNext(EnrollmentHandler nextHandler)
        {
            _nextHandler = nextHandler;
            return nextHandler;
        }
        public virtual void Handle(Club club, Participant participant)
        {
            _nextHandler?.Handle(club, participant);
        }
    }
    public class DuplicateEnrollmentHandler : EnrollmentHandler // проверка на дубликат
    {
        private readonly ITableTarget<Enrollment> _enrollmentTarget;
        public DuplicateEnrollmentHandler(ITableTarget<Enrollment>? enrollmentTarget = null)
        {
            _enrollmentTarget = enrollmentTarget ?? new EnrollmentsTableTarget();
        }
        public override void Handle(Club club, Participant participant)
        {
            bool alreadyEnrolled = _enrollmentTarget.FetchAll()
                .Any(e => e.ClubId == club.Id && e.ParticipantId == participant.Id);
            if (alreadyEnrolled)
                throw new InvalidOperationException($"Участник {participant.FullName} уже записан в кружок «{club.Name}»!");
            base.Handle(club, participant);
        }
    }
    public class CapacityCheckHandler : EnrollmentHandler
    {
        private readonly ITableTarget<Enrollment> _enrollmentTarget;
        public CapacityCheckHandler(ITableTarget<Enrollment>? enrollmentTarget = null)
        {
            _enrollmentTarget = enrollmentTarget ?? new EnrollmentsTableTarget();
        }
        public override void Handle(Club club, Participant participant)
        {
            int currentCount = _enrollmentTarget.FetchAll().Count(e => e.ClubId == club.Id);
            if (!club.HasFreePlaces(currentCount))
                throw new InvalidOperationException($"В кружке «{club.Name}» больше нет свободных мест!");

            base.Handle(club, participant);
        }
    }
    public class AgeCheckHandler : EnrollmentHandler // проверка возраста
    {
        private readonly ITableTarget<Participant> _participantTarget;

        public AgeCheckHandler(ITableTarget<Participant>? participantTarget = null)
        {
            _participantTarget = participantTarget ?? new ParticipantsTableTarget();
        }

        public override void Handle(Club club, Participant participant)
        {
            var targetParticipant = _participantTarget.FetchAll()
                .FirstOrDefault(p => p.Id == participant.Id) ?? participant;
            int age = targetParticipant.CalculateAge();
            if (!club.IsAgeAllowed(age))
                throw new InvalidOperationException($"Участник младше минимального возраста кружка!");
            base.Handle(club, participant);
        }
    }
}
