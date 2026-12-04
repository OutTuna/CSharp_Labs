using System.Globalization;
using System.Text;
using ClinicApp.Interfaces;
using ClinicApp.Models;
using ClinicApp.Enums;
using ClinicApp.Managers;
using ClinicApp.Comparators;
using ClinicApp.Utils;
using ClinicApp.Events;
using ClinicApp.Extensions;

namespace ClinicApp;

class Program {
    static void Main() {
        Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
        Console.OutputEncoding = Encoding.UTF8;
        Clinic clinic = new Clinic("Медична Клініка");

        clinic.Appointments.AppointmentBooked += OnAppointmentBookedConsole;

        SeedClinic(clinic);

        SeedMedicalRecords(clinic);

        if (clinic.Session.Exists()) {
            Console.Write("Знайдено збережену сесію. Завантажити? (y/n): ");

            if (ReadYes()) {
                try {
                    int loaded = clinic.Session.Load(clinic);
                    Console.WriteLine($"Завантажено {loaded} пацієнтів.");
                    clinic.Logger.LogInfo($"Сесію завантажено: {loaded} пацієнтів");
                }
                catch (IOException e) {
                    Console.WriteLine("Помилка читання сесії: " + e.Message);
                    clinic.Logger.LogError("Помилка читання сесії: " + e.Message);
                }
            }
        }

        while (true) {
            Console.WriteLine();
            Console.WriteLine("1. Пацієнти — реєстрація, пошук");
            Console.WriteLine("2. Лікарі — персонал, розклад");
            Console.WriteLine("3. Записи — створення, скасування");
            Console.WriteLine("4. Медична картка — діагнози, аналізи, рецепти");
            Console.WriteLine("5. Рахунки — оплата, борги");
            Console.WriteLine("6. Черга — очікування, прийом");
            Console.WriteLine("7. Звіт клініки — статистика, навантаження");
            Console.WriteLine("8. Аналітика — статистика лікарів і пацієнтів");
            Console.WriteLine("9. Плани лікування — рефлексія, атрибути");
            Console.WriteLine("10. Файли — журнал, звіти, імпорт");
            Console.WriteLine("11. Звіти — спеціальності, топ лікарів, виручка");
            Console.WriteLine("12. Фільтри — Func, Action, Pipeline");
            Console.WriteLine("0. Вихід — завершення роботи");
            Console.Write("Ваш вибір: ");

            string choice = Console.ReadLine()!;

            if (choice == "1") {
                PatientsMenu(clinic);
            } else if (choice == "2") {
                DoctorsMenu(clinic);
            } else if (choice == "3") {
                AppointmentsMenu(clinic);
            } else if (choice == "4") {
                MedicalRecordsMenu(clinic);
            } else if (choice == "5") {
                BillingMenu(clinic);
            } else if (choice == "6") {
                WaitingRoomMenu(clinic);
            } else if (choice == "7") {
                clinic.GenerateReport();
                Pause();
            } else if (choice == "8") {
                AnalyticsMenu(clinic);
            } else if (choice == "9") {
                TreatmentPlansMenu(clinic);
            } else if (choice == "10") {
                FilesMenu(clinic);
            } else if (choice == "11") {
                ReportsMenu(clinic);
            } else if (choice == "12") {
                FunctionalMenu(clinic);
            } else if (choice == "0") {
                Console.WriteLine();
                clinic.Tracker.PrintSummary();

                try {
                    clinic.Tracker.SaveSummary();
                }
                catch (IOException e) {
                    Console.WriteLine("Помилка збереження підсумку: " + e.Message);
                    clinic.Logger.LogError("Помилка збереження підсумку: " + e.Message);
                }

                Console.WriteLine();
                Console.Write("Зберегти сесію? (y/n): ");

                if (ReadYes()) {
                    try {
                        clinic.Session.Save(clinic);
                        Console.WriteLine("Сесію збережено.");
                        clinic.Logger.LogInfo($"Сесію збережено: {clinic.Patients.Count} пацієнтів");
                    }
                    catch (IOException e) {
                        Console.WriteLine("Помилка збереження сесії: " + e.Message);
                        clinic.Logger.LogError("Помилка збереження сесії: " + e.Message);
                    }
                }

                break;
            } else {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    static void FunctionalMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("── Фільтри ─────────────────────");
            Console.WriteLine("  1. Неоплачені прийоми і загальна сума");
            Console.WriteLine("  2. Майбутні записи дорожчі за N грн");
            Console.WriteLine("  3. Повнолітні пацієнти");
            Console.WriteLine("  4. Лікарі з хоч одним записом");
            Console.WriteLine("  5. Термінові і майбутні");
            Console.WriteLine("  6. Термінові або прострочені");
            Console.WriteLine("  7. Дві дії над кожним записом");
            Console.WriteLine("  8. Повний пайплайн: фільтр → дія");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string? choice = Console.ReadLine();
            if (choice == "0" || choice == null) {
                return;
            }

            Appointment[] all = clinic.Appointments.GetAll();

            if (choice == "1") {
                Appointment[] unpaid = all.Unpaid().ToArray();
                clinic.Appointments.DisplayList(unpaid);
                Console.WriteLine($"Загальна сума: {unpaid.TotalCost():F2} грн");
            } else if (choice == "2") {
                string input = ReadRecordText("Поріг, грн: ");

                if (!decimal.TryParse(input, out decimal threshold)) {
                    Console.WriteLine("Некоректне число. Використовуйте крапку для дробової частини.");
                    continue;
                }

                clinic.Appointments.DisplayList(all.Upcoming().CostAbove(threshold).ToArray());
            } else if (choice == "3") {
                Patient[] adults = clinic.Patients.GetAll().Adults().ToArray();
                if (adults.Length == 0) {
                    Console.WriteLine("Повнолітніх пацієнтів немає.");
                }

                foreach (Patient patient in adults) {
                    Console.WriteLine(patient);
                }
            } else if (choice == "4") {
                Doctor[] busy = clinic.Doctors.GetAll().WithAppointments(all).ToArray();
                if (busy.Length == 0) {
                    Console.WriteLine("Жоден лікар ще не має записів.");
                }

                foreach (Doctor doctor in busy) {
                    Console.WriteLine(doctor);
                }
            } else if (choice == "5") {
                Appointment[] result = new AppointmentFilter()
                    .Add(a => a is UrgentAppointment)
                    .And(a => a.IsUpcoming)
                    .Apply(all)
                    .ToArray();

                clinic.Appointments.DisplayList(result);
            } else if (choice == "6") {
                Appointment[] overdue = all.Overdue().ToArray();
                Appointment[] result = new AppointmentFilter()
                    .Add(a => a is UrgentAppointment)
                    .Or(a => overdue.Contains(a))
                    .Apply(all)
                    .ToArray();

                clinic.Appointments.DisplayList(result);
            } else if (choice == "7") {
                if (all.Length == 0) {
                    Console.WriteLine("Записів не знайдено.");
                } else {
                    new AppointmentProcessor()
                        .Combine(
                            a => clinic.Appointments.DisplayAppointment(a),
                            a => clinic.Logger.LogInfo($"Оброблено запис #{a.Id}: {a.GetDescription()}, {a.GetCost():F2} грн"))
                        .Execute(all);

                    Console.WriteLine($"Записи виведено і занесено в журнал: {all.Length}.");
                }
            } else if (choice == "8") {
                clinic.Pipeline.Reset();

                int count = clinic.Pipeline
                    .Filter(a => !a.IsPaid)
                    .Filter(a => !a.IsCancelled)
                    .Then(a => clinic.Appointments.DisplayAppointment(a))
                    .Execute(all);

                Console.WriteLine($"Оброблено: {count} записів.");
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static void ReportsMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("── Звіти ───────────────────────");
            Console.WriteLine("  1. Спеціальності");
            Console.WriteLine("  2. Найзавантаженіший лікар");
            Console.WriteLine("  3. Пацієнти з кількома візитами");
            Console.WriteLine("  4. Топ-3 лікарів за виручкою");
            Console.WriteLine("  5. Чи є термінові записи");
            Console.WriteLine("  6. Активні спеціальності");
            Console.WriteLine("  7. Виручка по місяцях");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string? choice = Console.ReadLine();
            if (choice == "0" || choice == null) {
                return;
            }

            if (choice == "1") {
                SpecialityReport[] reports = clinic.Reports.GetSpecialityStats().ToArray();
                if (reports.Length == 0) {
                    Console.WriteLine("У клініці ще немає лікарів.");
                }

                foreach (SpecialityReport report in reports) {
                    Console.WriteLine(report);
                }
            } else if (choice == "2") {
                string? name = clinic.Reports.FindBusiestDoctorName();

                if (name == null) {
                    Console.WriteLine("Найзавантаженішого лікаря немає — у клініці немає лікарів.");
                } else {
                    Console.WriteLine($"Найзавантаженіший лікар: {name}");
                }
            } else if (choice == "3") {
                if (!ReadRecordInt("Мінімальна кількість візитів: ", out int minVisits)) {
                    continue;
                }

                if (minVisits < 1) {
                    Console.WriteLine("Кількість візитів має бути не менше 1.");
                    continue;
                }

                string[] names = clinic.Reports.GetPatientsWithMultipleVisits(minVisits).ToArray();
                if (names.Length == 0) {
                    Console.WriteLine($"Немає пацієнтів, у яких {minVisits} або більше візитів.");
                }

                foreach (string patientName in names) {
                    Console.WriteLine($"  {patientName}");
                }
            } else if (choice == "4") {
                DoctorStats[] top = clinic.Reports.GetTopEarners(3).ToArray();
                if (top.Length == 0) {
                    Console.WriteLine("У клініці ще немає лікарів.");
                }

                for (int i = 0; i < top.Length; i++) {
                    Console.WriteLine($"  {i + 1}. {top[i].FullName} — {top[i].TotalRevenue:F2} грн");
                }
            } else if (choice == "5") {
                if (clinic.Reports.HasAnyUrgentAppointments()) {
                    Console.WriteLine("Так, є термінові записи.");
                } else {
                    Console.WriteLine("Ні, термінових записів немає.");
                }
            } else if (choice == "6") {
                Speciality[] specialities = clinic.Reports.GetActiveSpecialities().ToArray();
                if (specialities.Length == 0) {
                    Console.WriteLine("У клініці ще немає лікарів.");
                }

                foreach (Speciality speciality in specialities) {
                    Console.WriteLine($"  {ClinicFormatter.FormatSpeciality(speciality)}");
                }
            } else if (choice == "7") {
                (int Year, int Month, decimal Total)[] months = clinic.Reports.GetMonthlyRevenue().ToArray();
                if (months.Length == 0) {
                    Console.WriteLine("Записів на прийом ще немає — виручки немає.");
                }

                foreach ((int Year, int Month, decimal Total) month in months) {
                    Console.WriteLine($"{month.Year}/{month.Month.ToString("D2")} — {month.Total:F2} грн");
                }
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static void OnAppointmentBookedConsole(object? sender, AppointmentEventArgs e) {
        Console.WriteLine($"  [EVENT] Запис #{e.AppointmentId} створено: пацієнт #{e.PatientId} → лікар #{e.DoctorId}, {e.ScheduledAt:dd.MM.yyyy HH:mm}");
    }

    static bool ReadYes() {
        string? answer = Console.ReadLine();
        return answer != null && answer.Trim().ToLower() == "y";
    }

    static void FilesMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("── Файли ───────────────────────");
            Console.WriteLine("  1. Останні рядки лога");
            Console.WriteLine("  2. Очистити лог");
            Console.WriteLine("  3. Експортувати всі звіти");
            Console.WriteLine("  4. Імпорт пацієнтів з CSV");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string? choice = Console.ReadLine();
            if (choice == "0" || choice == null) {
                return;
            }

            if (choice == "1") {
                if (!ReadRecordInt("Скільки рядків показати: ", out int count)) {
                    continue;
                }

                string[] lines = clinic.Logger.GetLastLines(count);
                if (lines.Length == 0) {
                    Console.WriteLine("Лог порожній.");
                }

                for (int i = 0; i < lines.Length; i++) {
                    Console.WriteLine(lines[i]);
                }
            } else if (choice == "2") {
                clinic.Logger.Clear();
                Console.WriteLine("Лог очищено.");
            } else if (choice == "3") {
                try {
                    string[] paths = clinic.Exporter.ExportAll();
                    Console.WriteLine("Звіти збережено:");

                    for (int i = 0; i < paths.Length; i++) {
                        Console.WriteLine($"  {paths[i]}");
                    }

                    clinic.Logger.LogInfo($"Експортовано звітів: {paths.Length}");
                }
                catch (IOException e) {
                    Console.WriteLine("Помилка запису: " + e.Message);
                    clinic.Logger.LogError("Помилка експорту: " + e.Message);
                }
                catch (UnauthorizedAccessException e) {
                    Console.WriteLine("Помилка запису: " + e.Message);
                    clinic.Logger.LogError("Помилка експорту: " + e.Message);
                }
            } else if (choice == "4") {
                string path = ReadRecordText("Шлях до CSV-файлу: ");
                ImportResult result = CsvImporter.ImportPatients(clinic, path);
                result.Print();
                clinic.Logger.LogInfo($"Імпорт з {path}: імпортовано {result.Imported}, пропущено {result.Skipped}");
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static void TreatmentPlansMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("── Плани лікування ────────────────────");
            Console.WriteLine("  1. Показати всі плани");
            Console.WriteLine("  2. Додати план лікування");
            Console.WriteLine("  3. Плани пацієнта");
            Console.WriteLine("  4. Активувати план");
            Console.WriteLine("  5. Завершити план");
            Console.WriteLine("  6. Скасувати план");
            Console.WriteLine("  7. Інформація про тип TreatmentPlan");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string? choice = Console.ReadLine();
            if (choice == "0" || choice == null) {
                return;
            }

            if (choice == "1") {
                DisplayPlans(clinic.TreatmentPlans.GetAll());
            } else if (choice == "2") {
                TreatmentPlan plan = FormBuilder.Build<TreatmentPlan>();
                clinic.TreatmentPlans.Add(plan);
            } else if (choice == "3") {
                if (!ReadRecordInt("ID пацієнта: ", out int patientId)) {
                    continue;
                }

                DisplayPlans(clinic.TreatmentPlans.GetByPatient(patientId));
            } else if (choice == "4" || choice == "5" || choice == "6") {
                if (!ReadRecordInt("ID плану: ", out int planId)) {
                    continue;
                }

                TreatmentPlan? plan = clinic.TreatmentPlans.GetById(planId);
                if (plan == null) {
                    Console.WriteLine("План не знайдено.");
                } else {
                    bool changed;

                    if (choice == "4") {
                        changed = plan.Activate();
                    } else if (choice == "5") {
                        changed = clinic.TreatmentPlans.Complete(plan.Id);
                    } else {
                        changed = plan.Cancel();
                    }

                    if (changed) {
                        Console.WriteLine($"План [{plan.Id}] тепер має статус {plan.Status}.");
                    } else {
                        Console.WriteLine($"Перехід неможливий: план [{plan.Id}] має статус {plan.Status}.");
                    }
                }
            } else if (choice == "7") {
                ModelValidator.PrintInfo(typeof(TreatmentPlan));
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static void DisplayPlans(TreatmentPlan[] plans) {
        if (plans.Length == 0) {
            Console.WriteLine("Планів не знайдено.");
            return;
        }

        foreach (TreatmentPlan plan in plans) {
            Console.WriteLine(plan);
        }
    }

    static void AnalyticsMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("── Аналітика ───────────────────");
            Console.WriteLine("  1. Лікарі за навантаженням");
            Console.WriteLine("  2. Лікарі за виручкою");
            Console.WriteLine("  3. Лікарі за іменем");
            Console.WriteLine("  4. Пацієнти за кількістю візитів");
            Console.WriteLine("  5. Пацієнти за витратами");
            Console.WriteLine("  0. Назад");
            Console.Write("Оберіть: ");

            string? choice = Console.ReadLine();
            if (choice == "0" || choice == null) {
                return;
            }

            if (choice == "1" || choice == "2" || choice == "3") {
                List<DoctorStats> doctors = CollectDoctorStats(clinic);

                if (choice == "1") {
                    doctors.Sort();
                } else if (choice == "2") {
                    doctors.Sort(new DoctorStatsByRevenue());
                } else {
                    doctors.Sort(new DoctorStatsByName());
                }

                if (doctors.Count == 0) {
                    Console.WriteLine("Список лікарів порожній.");
                }

                foreach (DoctorStats stats in doctors) {
                    Console.WriteLine(stats);
                }
            } else if (choice == "4" || choice == "5") {
                List<PatientStats> patients = CollectPatientStats(clinic);

                if (choice == "4") {
                    patients.Sort();
                } else {
                    patients.Sort(new PatientStatsBySpent());
                }

                if (patients.Count == 0) {
                    Console.WriteLine("Список пацієнтів порожній.");
                }

                foreach (PatientStats stats in patients) {
                    Console.WriteLine(stats);
                }
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static List<DoctorStats> CollectDoctorStats(Clinic clinic) {
        List<DoctorStats> result = new List<DoctorStats>();

        foreach (DoctorStats stats in clinic.Analytics.ComputeDoctorStats()) {
            result.Add(stats);
        }

        return result;
    }

    static List<PatientStats> CollectPatientStats(Clinic clinic) {
        List<PatientStats> result = new List<PatientStats>();

        foreach (PatientStats stats in clinic.Analytics.ComputePatientStats()) {
            result.Add(stats);
        }

        return result;
    }

    static void WaitingRoomMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("── Черга ───────────────────────");
            Console.WriteLine("1. Додати пацієнта до черги");
            Console.WriteLine("2. Прийняти першого");
            Console.WriteLine("3. Хто перший?");
            Console.WriteLine("4. Переглянути всю чергу");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш вибір: ");

            string? choice = Console.ReadLine();
            if (choice == "0" || choice == null) {
                return;
            }

            if (choice == "1") {
                if (!ReadRecordInt("ID пацієнта: ", out int patientId)) {
                    continue;
                }

                Patient? patient = clinic.Patients.FindById(patientId);
                if (patient == null) {
                    Console.WriteLine("Пацієнта не знайдено.");
                    continue;
                }

                clinic.WaitingRoom.Enqueue(patient);
                Console.WriteLine($"Додано до черги: {patient.FullName}.");
            } else if (choice == "2" || choice == "3") {
                try {
                    if (choice == "2") {
                        Patient patient = clinic.WaitingRoom.Dequeue();
                        Console.WriteLine($"Прийнято: {patient.FullName}. У черзі лишилось: {clinic.WaitingRoom.Count}");
                    } else {
                        Console.WriteLine($"Перший у черзі: {clinic.WaitingRoom.Peek().FullName}.");
                    }
                } catch (InvalidOperationException e) {
                    Console.WriteLine(e.Message);
                }
            } else if (choice == "4") {
                Patient[] patients = clinic.WaitingRoom.ToArray();
                if (patients.Length == 0) {
                    Console.WriteLine("Черга порожня.");
                }

                for (int i = 0; i < patients.Length; i++) {
                    Console.WriteLine($"{i + 1}. {patients[i].FullName}");
                }
            } else {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    static void BillingMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("── Рахунки ───────────────────");
            Console.WriteLine("1. Борги пацієнта");
            Console.WriteLine("2. Всі неоплачені записи");
            Console.WriteLine("3. Оплатити запис");
            Console.WriteLine("4. Загальний борг клініки");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш вибір: ");

            string choice = Console.ReadLine()!;

            if (choice == "0") {
                return;
            }

            if (choice == "1") {
                clinic.Patients.DisplayAll();

                if (!ReadRecordPatient(clinic, out int patientId)) {
                    continue;
                }

                IPayable[] unpaid = clinic.Billing.GetUnpaidByPatient(patientId);
                clinic.Billing.DisplayUnpaid(unpaid);
                Console.WriteLine($"Борг пацієнта: {clinic.Billing.GetPatientDebt(patientId):F2}");
            } else if (choice == "2") {
                IPayable[] unpaid = clinic.Billing.GetAllUnpaid();
                clinic.Billing.DisplayUnpaid(unpaid);
            } else if (choice == "3") {
                if (!ReadRecordInt("ID запису: ", out int appointmentId)) {
                    continue;
                }

                if (clinic.Billing.PayAppointment(appointmentId)) {
                    Console.WriteLine("Запис оплачено.");
                } else {
                    Console.WriteLine("Помилка: запис не знайдено, вже оплачено або скасовано.");
                }
            } else if (choice == "4") {
                Console.WriteLine($"Загальний борг клініки: {clinic.Billing.GetTotalDebt():F2}");
            } else {
                Console.WriteLine("Невідомий пункт меню.");
            }
        }
    }

    static void SeedMedicalRecords(Clinic clinic)
    {
        clinic.MedicalRecords.Add(new Diagnosis(1, 1, DateTime.Today.AddDays(-30), "I10", "Гіпертонічна хвороба", true));
        clinic.MedicalRecords.Add(new Diagnosis(1, 2, DateTime.Today.AddDays(-5), "J06.9", "Гострий ринофарингіт"));
        clinic.MedicalRecords.Add(new LabResult(1, 1, DateTime.Today.AddDays(-7), "Гемоглобін", 145, "г/л", "120–160", true));
        clinic.MedicalRecords.Add(new LabResult(1, 1, DateTime.Today.AddDays(-7), "Холестерин", 6.2, "ммоль/л", "< 5.2", false));
        clinic.MedicalRecords.Add(new Prescription(1, 1, DateTime.Today.AddDays(-5), "Лізиноприл", "10 мг", 30, "1 раз на добу вранці"));
        clinic.MedicalRecords.Add(new Prescription(2, 2, DateTime.Today.AddDays(-40), "Ібупрофен", "200 мг", 10));
        clinic.MedicalRecords.Add(new Diagnosis(2, 2, DateTime.Today.AddDays(-40), "G44.2", "Головний біль напруження"));
        clinic.MedicalRecords.Add(new LabResult(3, 3, DateTime.Today, "Глюкоза", 4.8, "ммоль/л", "3.3–5.5", true));
    }

    static void MedicalRecordsMenu(Clinic clinic)
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("── Медична картка ────────────");
            Console.WriteLine("1. Картка пацієнта");
            Console.WriteLine("2. Усі записи пацієнта");
            Console.WriteLine("3. Додати діагноз");
            Console.WriteLine("4. Додати аналіз");
            Console.WriteLine("5. Додати рецепт");
            Console.WriteLine("6. Записи лікаря");
            Console.WriteLine("0. Назад");
            Console.Write("Оберіть: ");
            string choice = Console.ReadLine()!;
            if (choice == "0")
                return;

            if (choice == "1" || choice == "2")
            {
                clinic.Patients.DisplayAll();
                if (!ReadRecordPatient(clinic, out int patientId))
                    continue;
                if (choice == "1")
                    clinic.MedicalRecords.DisplayPatientSummary(patientId);
                else
                {
                    MedicalRecord[] records = clinic.MedicalRecords.GetByPatient(patientId);
                    clinic.MedicalRecords.DisplayList(records);
                }
            }
            else if (choice == "3" || choice == "4" || choice == "5")
                AddMedicalRecord(clinic, choice);
            else if (choice == "6")
            {
                clinic.Doctors.DisplayAll();
                if (!ReadRecordDoctor(clinic, out int doctorId))
                    continue;
                clinic.MedicalRecords.DisplayList(clinic.MedicalRecords.GetByDoctor(doctorId));
            }
            else
                Console.WriteLine("Невідомий пункт меню.");
        }
    }

    static bool ReadRecordInt(string prompt, out int value)
    {
        Console.Write(prompt);
        if (int.TryParse(Console.ReadLine(), out value))
            return true;
        Console.WriteLine("Некоректне ціле число.");
        return false;
    }

    static bool ReadRecordFlag(string prompt, out bool value)
    {
        value = false;
        if (!ReadRecordInt(prompt, out int number))
            return false;
        if (number != 0 && number != 1)
        {
            Console.WriteLine("Введіть 1 або 0.");
            return false;
        }
        value = number == 1;
        return true;
    }

    static bool ReadRecordPatient(Clinic clinic, out int patientId)
    {
        if (!ReadRecordInt("ID пацієнта: ", out patientId))
            return false;
        if (clinic.Patients.FindById(patientId) != null)
            return true;
        Console.WriteLine("Пацієнта не знайдено.");
        return false;
    }

    static bool ReadRecordDoctor(Clinic clinic, out int doctorId)
    {
        if (!ReadRecordInt("ID лікаря: ", out doctorId))
            return false;
        if (clinic.Doctors.FindById(doctorId) != null)
            return true;
        Console.WriteLine("Лікаря не знайдено.");
        return false;
    }

    static string ReadRecordText(string prompt)
    {
        Console.Write(prompt);
        return (Console.ReadLine() ?? "").Trim();
    }

    static void AddMedicalRecord(Clinic clinic, string choice)
    {
        clinic.Patients.DisplayAll();
        clinic.Doctors.DisplayAll();
        if (!ReadRecordPatient(clinic, out int patientId))
            return;
        if (!ReadRecordDoctor(clinic, out int doctorId))
            return;

        try
        {
            if (choice == "3")
            {
                string code = ReadRecordText("Код діагнозу (напр. J06.9): ");
                string description = ReadRecordText("Опис: ");
                if (!ReadRecordFlag("Хронічне? (1=так, 0=ні): ", out bool chronic))
                    return;
                clinic.MedicalRecords.Add(new Diagnosis(patientId, doctorId, DateTime.Today, code, description, chronic));
            }
            else if (choice == "4")
            {
                string name = ReadRecordText("Назва аналізу: ");
                string input = ReadRecordText("Значення (число з крапкою): ");
                if (!double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    Console.WriteLine("Некоректне число. Використовуйте крапку для дробової частини.");
                    return;
                }
                string unit = ReadRecordText("Одиниці виміру: ");
                string range = ReadRecordText("Норма (напр. 4.0–9.0): ");
                if (!ReadRecordFlag("В нормі? (1=так, 0=ні): ", out bool normal))
                    return;
                clinic.MedicalRecords.Add(new LabResult(patientId, doctorId, DateTime.Today, name, value, unit, range, normal));
            }
            else
            {
                string medication = ReadRecordText("Препарат: ");
                string dosage = ReadRecordText("Дозування (10 мг): ");
                if (!ReadRecordInt("Кількість днів: ", out int days))
                    return;
                string instructions = ReadRecordText("Інструкція (Enter — пропустити): ");
                clinic.MedicalRecords.Add(new Prescription(patientId, doctorId, DateTime.Today, medication, dosage, days, instructions));
            }
        }
        catch (ArgumentOutOfRangeException e)
        {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
        catch (ArgumentException e)
        {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
    }
    static void SeedClinic(Clinic clinic) {
        clinic.Patients.Add(new Patient("Іван", "Петренко", new DateTime(1985, 5, 10), BloodType.APositive, "0501234567"));
        clinic.Patients.Add(new Patient("Олена", "Коваль", new DateTime(1993, 8, 22), BloodType.BNegative, "0672345678"));
        clinic.Patients.Add(new Patient("Максим", "Бойко", new DateTime(2010, 3, 15), BloodType.OPositive, "0933456789"));
        clinic.Patients.Add(new Patient("Марія", "Ткач"));

        Doctor d1 = new Doctor("Олег", "Сидоренко", Speciality.Cardiology, "LIC-001", "0441234567");
        d1.Schedule = new WorkSchedule(8, 16);
        clinic.Doctors.Add(d1);

        Doctor d2 = new Doctor("Наталія", "Мороз", Speciality.Neurology, "LIC-002", "0442345678");
        d2.Schedule = new WorkSchedule(9, 18);
        clinic.Doctors.Add(d2);

        Doctor d3 = new Doctor("Андрій", "Власенко", Speciality.Pediatrics, "LIC-003", "0443456789");
        clinic.Doctors.Add(d3);

        Doctor d4 = new Doctor("Марія", "Іваненко", Speciality.Cardiology, "LIC-004", "0445678901");
        d4.Schedule = new WorkSchedule(12, 20);
        clinic.Doctors.Add(d4);

        WorkSchedule morning = new WorkSchedule(8, 16);
        WorkSchedule copy = morning;
        Console.WriteLine();
        Console.WriteLine($"[Експеримент] morning = {morning}");
        Console.WriteLine($"[Експеримент] copy    = {copy}");
        Console.WriteLine("[Експеримент] WorkSchedule — value type: copy і morning незалежні.");
        Console.WriteLine("[Експеримент] Start/End — get-only, тому copy.Start = 5 не скомпілюється.");
        Console.WriteLine();

        DateTime tomorrow = DateTime.Today.AddDays(1);

        clinic.Appointments.Book(1, 1, tomorrow.AddHours(10), 30);
        clinic.Appointments.BookUrgent(2, 2, tomorrow.AddHours(11), "біль у грудях");
        clinic.Appointments.BookSpecialist(3, 3, tomorrow.AddDays(1).AddHours(9), "педіатрія");

        UrgentAppointment urgent = new UrgentAppointment(1, 1, tomorrow.AddHours(12), "тест");
        Appointment appointment = urgent;

        // тому що GetDescription віртуальний, а в підкласі є override
        // тому що GetPriority не віртуальний, а new просто його ховає
        // щоб пріоритет теж так працював, треба virtual у Appointment і override замість new у UrgentAppointment
        Console.WriteLine();
        Console.WriteLine("== new vs override ==");
        Console.WriteLine($"Через Appointment: {appointment.GetDescription()} | пріоритет {appointment.GetPriority()}");
        Console.WriteLine($"Через UrgentAppointment: {urgent.GetDescription()} | пріоритет {urgent.GetPriority()}");
    }

    static void PatientsMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("1. Показати всіх");
            Console.WriteLine("2. Додати пацієнта");
            Console.WriteLine("3. Знайти за ім'ям");
            Console.WriteLine("4. Видалити за ID");
            Console.WriteLine("5. Статистика");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш вибір: ");

            string choice = Console.ReadLine()!;

            if (choice == "0") {
                return;
            }

            if (choice == "1") {
                clinic.Patients.DisplayAll();
            } else if (choice == "2") {
                AddPatient(clinic);
            } else if (choice == "3") {
                FindPatientsByName(clinic);
            } else if (choice == "4") {
                RemovePatientById(clinic);
            } else if (choice == "5") {
                clinic.Patients.DisplayStats();
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static void DoctorsMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("1. Показати всіх");
            Console.WriteLine("2. Додати лікаря");
            Console.WriteLine("3. Знайти за спеціальністю");
            Console.WriteLine("4. Видалити за ID");
            Console.WriteLine("5. Статистика");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш вибір: ");

            string choice = Console.ReadLine()!;

            if (choice == "0") {
                return;
            }

            if (choice == "1") {
                clinic.Doctors.DisplayAll();
            } else if (choice == "2") {
                AddDoctor(clinic);
            } else if (choice == "3") {
                FindDoctorsBySpeciality(clinic);
            } else if (choice == "4") {
                RemoveDoctorById(clinic);
            } else if (choice == "5") {
                clinic.Doctors.DisplayStats();
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static void AppointmentsMenu(Clinic clinic) {
        while (true) {
            Console.WriteLine();
            Console.WriteLine("1. Показати майбутні записи");
            Console.WriteLine("2. Показати записи пацієнта");
            Console.WriteLine("3. Показати записи лікаря");
            Console.WriteLine("4. Показати записи на дату");
            Console.WriteLine("5. Створити запис");
            Console.WriteLine("6. Скасувати запис");
            Console.WriteLine("7. Завершити запис");
            Console.WriteLine("9. За типом прийому");
            Console.WriteLine("0. Назад");
            Console.Write("Ваш вибір: ");

            string choice = Console.ReadLine()!;

            if (choice == "0") {
                return;
            }

            if (choice == "1") {
                clinic.Appointments.DisplayList(clinic.Appointments.GetUpcoming());
            } else if (choice == "2") {
                ShowAppointmentsByPatient(clinic);
            } else if (choice == "3") {
                ShowAppointmentsByDoctor(clinic);
            } else if (choice == "4") {
                ShowAppointmentsByDate(clinic);
            } else if (choice == "5") {
                BookAppointment(clinic);
            } else if (choice == "6") {
                CancelAppointment(clinic);
            } else if (choice == "7") {
                CompleteAppointment(clinic);
            } else if (choice == "9") {
                ShowAppointmentsByType(clinic);
            } else {
                Console.WriteLine("Невідомий пункт меню.");
                continue;
            }

            Pause();
        }
    }

    static void ShowAppointmentsByType(Clinic clinic) {
        Console.WriteLine("1. Термінові");
        Console.WriteLine("2. Консультації спеціаліста");
        Console.WriteLine("3. Звичайні");
        Console.Write("Ваш вибір: ");

        string choice = Console.ReadLine()!;

        if (choice == "1") {
            clinic.Appointments.DisplayList(clinic.Appointments.GetUrgent());
        } else if (choice == "2") {
            clinic.Appointments.DisplayList(clinic.Appointments.GetSpecialist());
        } else if (choice == "3") {
            clinic.Appointments.DisplayList(clinic.Appointments.GetRegular());
        } else {
            Console.WriteLine("Невідомий пункт меню.");
        }
    }

    static void ShowSchedule(Clinic clinic) {
        string dateText = ReadNonEmpty("Введіть дату (дд.мм.рррр): ", "");

        DateTime date;

        if (!DateTime.TryParse(dateText, out date)) {
            Console.WriteLine("Некоректна дата.");
            return;
        }

        clinic.DisplaySchedule(date);
    }

    static void TestGrowablePatientManager() {
        GrowablePatientManager manager = new GrowablePatientManager();

        Console.WriteLine();
        Console.WriteLine("Тест GrowablePatientManager");
        Console.WriteLine("Додаємо пацієнтів одного за одним...");

        bool tenthSaved = false;
        int tenthId = 0;

        for (int i = 1; i <= 20; i++) {
            Patient patient = new Patient("Тест", "Пацієнт" + i, new DateTime(1990, 1, 1), BloodType.APositive, "0000000000");

            if (i == 10) {
                tenthSaved = true;
                tenthId = patient.Id;
            }

            manager.Add(patient);

            Console.WriteLine($"Додано [{patient.Id}]. Розмір: {manager.Count} / {manager.Capacity}");
        }

        Console.WriteLine();
        Console.WriteLine("Тест пошуку:");

        if (tenthSaved) {
            Patient found = manager.FindById(tenthId);

            if (found == null) {
                Console.WriteLine($"FindById({tenthId}) → не знайдено");
            } else {
                Console.WriteLine($"FindById({tenthId}) → {found.FullName}");
            }
        }

        Patient notFound = manager.FindById(999999);

        if (notFound == null) {
            Console.WriteLine("FindById(999999) → не знайдено");
        } else {
            Console.WriteLine($"FindById(999999) → {notFound.FullName}");
        }

        Console.WriteLine();
        Console.WriteLine("Порівняння:");
        Console.WriteLine("PatientManager:         100 місць (фіксовано)");
        Console.WriteLine($"GrowablePatientManager: {manager.Capacity} місця (зросте при потребі)");

        Console.WriteLine();
        manager.DisplayAll();
    }

    static void AddPatient(Clinic clinic) {
        try {
            string firstName = ReadNonEmpty("Ім'я: ", "Невідомий");
            string lastName = ReadNonEmpty("Прізвище: ", "Пацієнт");

            string dateText = ReadNonEmpty("Дата народження (дд.мм.рррр): ", "");

            DateTime dateOfBirth;

            if (!DateTime.TryParse(dateText, out dateOfBirth)) {
                dateOfBirth = new DateTime(2000, 1, 1);
                Console.WriteLine("Дата розпізнана некоректно. Використано 01.01.2000.");
            }

            BloodType bloodType = ReadBloodType();
            string phone = ReadNonEmpty("Телефон: ", "0000000000");

            Patient patient = new Patient(firstName, lastName, dateOfBirth, bloodType, phone);

            clinic.Patients.Add(patient);
        }
        catch (ArgumentOutOfRangeException e) {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
        catch (ArgumentException e) {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
    }

    static void AddDoctor(Clinic clinic) {
        try {
            string firstName = ReadNonEmpty("Ім'я: ", "Невідомий");
            string lastName = ReadNonEmpty("Прізвище: ", "Лікар");
            Speciality speciality = ReadSpeciality();
            string licenseNumber = ReadNonEmpty("Номер ліцензії: ", "LIC-000");
            string phone = ReadNonEmpty("Телефон: ", "0000000000");

            Doctor doctor = new Doctor(firstName, lastName, speciality, licenseNumber, phone);

            Console.WriteLine("Графік роботи (залиште порожнім для 8–17):");

            string startText = ReadNonEmpty("Початок роботи (година, напр. 8): ", "");
            string endText = ReadNonEmpty("Кінець роботи (година, напр. 17): ", "");

            int startHour = 8;
            int endHour = 17;

            if (startText.Length > 0) {
                int parsedStart;

                if (int.TryParse(startText, out parsedStart)) {
                    startHour = parsedStart;
                } else {
                    Console.WriteLine("Некоректна година. Використано 8.");
                }
            }

            if (endText.Length > 0) {
                int parsedEnd;

                if (int.TryParse(endText, out parsedEnd)) {
                    endHour = parsedEnd;
                } else {
                    Console.WriteLine("Некоректна година. Використано 17.");
                }
            }

            doctor.Schedule = new WorkSchedule(startHour, endHour);

            clinic.Doctors.Add(doctor);
            clinic.Logger.LogInfo($"Додано лікаря #{doctor.Id}: {doctor.FullName}");
        }
        catch (ArgumentOutOfRangeException e) {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
        catch (ArgumentException e) {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
    }

    static BloodType ReadBloodType() {
        BloodType[] values = Enum.GetValues<BloodType>();

        Console.WriteLine("Група крові:");
        for (int i = 0; i < values.Length; i++) {
            Console.WriteLine($"  {i}. {values[i]}");
        }

        string input = ReadNonEmpty("Виберіть номер: ", "0");
        int index;

        if (!int.TryParse(input, out index) || index < 0 || index >= values.Length) {
            Console.WriteLine("Некоректний вибір. Використано Unknown.");
            return BloodType.Unknown;
        }

        return (BloodType)index;
    }

    static Speciality ReadSpeciality() {
        Speciality[] values = Enum.GetValues<Speciality>();

        Console.WriteLine("Спеціальність:");
        for (int i = 0; i < values.Length; i++) {
            Console.WriteLine($"  {i}. {values[i]}");
        }

        string input = ReadNonEmpty("Виберіть номер: ", "0");
        int index;

        if (!int.TryParse(input, out index) || index < 0 || index >= values.Length) {
            Console.WriteLine("Некоректний вибір. Використано General.");
            return Speciality.General;
        }

        return (Speciality)index;
    }

    static void FindPatientsByName(Clinic clinic) {
        string query = ReadNonEmpty("Введіть частину імені або прізвища: ", "");

        if (query.Length == 0) {
            Console.WriteLine("Пошуковий запит порожній.");
            return;
        }

        Patient[] found = clinic.Patients.FindByName(query);

        if (found.Length == 0) {
            Console.WriteLine("Нічого не знайдено.");
            return;
        }

        for (int i = 0; i < found.Length; i++) {
            Console.WriteLine(found[i]);
        }
    }

    static void FindDoctorsBySpeciality(Clinic clinic) {
        string query = ReadNonEmpty("Введіть частину спеціальності: ", "");

        if (query.Length == 0) {
            Console.WriteLine("Пошуковий запит порожній.");
            return;
        }

        Doctor[] found = clinic.Doctors.FindBySpeciality(query);

        if (found.Length == 0) {
            Console.WriteLine("Нічого не знайдено.");
            return;
        }

        for (int i = 0; i < found.Length; i++) {
            Console.WriteLine(found[i]);
        }
    }

    static void RemovePatientById(Clinic clinic) {
        string input = ReadNonEmpty("Введіть ID пацієнта для видалення: ", "");

        int id;

        if (!int.TryParse(input, out id)) {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        if (clinic.Patients.Remove(id)) {
            Console.WriteLine($"Пацієнта з ID {id} видалено.");
        } else {
            Console.WriteLine($"Пацієнта з ID {id} не знайдено.");
        }
    }

    static void RemoveDoctorById(Clinic clinic) {
        string input = ReadNonEmpty("Введіть ID лікаря для видалення: ", "");

        int id;

        if (!int.TryParse(input, out id)) {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        if (clinic.Doctors.Remove(id)) {
            Console.WriteLine($"Лікаря з ID {id} видалено.");
        } else {
            Console.WriteLine($"Лікаря з ID {id} не знайдено.");
        }
    }

    static void ShowAppointmentsByPatient(Clinic clinic) {
        clinic.Patients.DisplayAll();

        string input = ReadNonEmpty("Введіть ID пацієнта: ", "");

        int id;

        if (!int.TryParse(input, out id)) {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        clinic.Appointments.DisplayList(clinic.Appointments.GetByPatient(id));
    }

    static void ShowAppointmentsByDoctor(Clinic clinic) {
        clinic.Doctors.DisplayAll();

        string input = ReadNonEmpty("Введіть ID лікаря: ", "");

        int id;

        if (!int.TryParse(input, out id)) {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        clinic.Appointments.DisplayList(clinic.Appointments.GetByDoctor(id));
    }

    static void ShowAppointmentsByDate(Clinic clinic) {
        string dateText = ReadNonEmpty("Введіть дату (дд.мм.рррр): ", "");

        DateTime date;

        if (!DateTime.TryParse(dateText, out date)) {
            Console.WriteLine("Некоректна дата.");
            return;
        }

        clinic.Appointments.DisplayList(clinic.Appointments.GetByDate(date));
    }

    static void BookAppointment(Clinic clinic) {
        try {
            clinic.Patients.DisplayAll();

            string patientInput = ReadNonEmpty("Введіть ID пацієнта: ", "");

            int patientId;

            if (!int.TryParse(patientInput, out patientId)) {
                Console.WriteLine("Некоректний ID пацієнта.");
                return;
            }

            clinic.Doctors.DisplayAll();

            string doctorInput = ReadNonEmpty("Введіть ID лікаря: ", "");

            int doctorId;

            if (!int.TryParse(doctorInput, out doctorId)) {
                Console.WriteLine("Некоректний ID лікаря.");
                return;
            }

            string dateText = ReadNonEmpty("Введіть дату (дд.мм.рррр): ", "");

            DateTime date;

            if (!DateTime.TryParse(dateText, out date)) {
                Console.WriteLine("Некоректна дата.");
                return;
            }

            string timeText = ReadNonEmpty("Введіть час (гг:хх): ", "");

            TimeSpan time;

            if (!TimeSpan.TryParse(timeText, out time)) {
                Console.WriteLine("Некоректний час.");
                return;
            }

            DateTime scheduledAt = date.Date + time;

            string durationText = ReadNonEmpty("Введіть тривалість у хвилинах (30 за замовчуванням): ", "");

            int durationMinutes = 30;

            if (durationText.Length > 0) {
                int parsedDuration;

                if (int.TryParse(durationText, out parsedDuration)) {
                    durationMinutes = parsedDuration;
                } else {
                    Console.WriteLine("Некоректна тривалість. Використано 30.");
                }
            }

            clinic.Appointments.Book(patientId, doctorId, scheduledAt, durationMinutes);
        }
        catch (ArgumentOutOfRangeException e) {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
        catch (ArgumentException e) {
            Console.WriteLine("Помилка: " + e.Message);
            clinic.Logger.LogWarning("Помилка введення: " + e.Message);
        }
    }

    static void CancelAppointment(Clinic clinic) {
        string input = ReadNonEmpty("Введіть ID запису для скасування: ", "");

        int id;

        if (!int.TryParse(input, out id)) {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        string reason = ReadNonEmpty("Введіть причину (або залиште порожнім): ", "");

        clinic.Appointments.Cancel(id, reason);
    }

    static void CompleteAppointment(Clinic clinic) {
        string input = ReadNonEmpty("Введіть ID запису для завершення: ", "");

        int id;

        if (!int.TryParse(input, out id)) {
            Console.WriteLine("Некоректний ID.");
            return;
        }

        clinic.Appointments.Complete(id);
    }

    static string ReadNonEmpty(string prompt, string defaultValue) {
        Console.Write(prompt);

        string input = Console.ReadLine()!;

        input = input.Trim();

        if (input.Length == 0) {
            return defaultValue;
        }

        return input;
    }

    static void Pause() {
        Console.WriteLine();
        Console.Write("Натисніть Enter, щоб продовжити...");
        Console.ReadLine();
    }
}
