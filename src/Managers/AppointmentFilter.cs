using ClinicApp.Models;

namespace ClinicApp.Managers;

public class AppointmentFilter {
    private Func<Appointment, bool>? _predicate;

    public AppointmentFilter Add(Func<Appointment, bool> predicate) {
        Func<Appointment, bool>? current = _predicate;

        if (current == null) {
            _predicate = predicate;
        } else {
            _predicate = a => current(a) && predicate(a);
        }

        return this;
    }

    public AppointmentFilter And(Func<Appointment, bool> predicate) {
        return Add(predicate);
    }

    public AppointmentFilter Or(Func<Appointment, bool> predicate) {
        Func<Appointment, bool>? current = _predicate;

        if (current == null) {
            _predicate = predicate;
        } else {
            _predicate = a => current(a) || predicate(a);
        }

        return this;
    }

    public AppointmentFilter Negate() {
        Func<Appointment, bool>? current = _predicate;

        if (current == null) {
            _predicate = a => false;
        } else {
            _predicate = a => !current(a);
        }

        return this;
    }

    public IEnumerable<Appointment> Apply(IEnumerable<Appointment> source) {
        if (_predicate == null) {
            return source;
        }

        return source.Where(_predicate);
    }

    public void Reset() {
        _predicate = null;
    }
}
