using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AnalyticsManager {
    private AppointmentManager _appointments;
    private DoctorManager _doctors;
    private PatientManager _patients;

    public AnalyticsManager(AppointmentManager appointments, DoctorManager doctors, PatientManager patients) {
        _appointments = appointments;
        _doctors = doctors;
        _patients = patients;
    }

    public IEnumerable<DoctorStats> ComputeDoctorStats() {
        Appointment[] appointments = _appointments.GetAll();

        return _doctors.GetAll().Select(d => {
            Appointment[] doctorAppointments = appointments.Where(a => a.DoctorId == d.Id).ToArray();
            DateTime lastDate = doctorAppointments.Any() ? doctorAppointments.Max(a => a.ScheduledAt) : DateTime.MinValue;

            return new DoctorStats(d.Id, d.FullName, doctorAppointments.Count(), doctorAppointments.Sum(a => a.GetCost()), lastDate);
        });
    }

    public IEnumerable<PatientStats> ComputePatientStats() {
        Appointment[] appointments = _appointments.GetAll();

        return _patients.GetAll().Select(p => {
            Appointment[] patientAppointments = appointments.Where(a => a.PatientId == p.Id).ToArray();
            DateTime lastDate = patientAppointments.Any() ? patientAppointments.Max(a => a.ScheduledAt) : DateTime.MinValue;

            return new PatientStats(p.Id, p.FullName, patientAppointments.Count(), patientAppointments.Sum(a => a.GetCost()), lastDate);
        });
    }
}
