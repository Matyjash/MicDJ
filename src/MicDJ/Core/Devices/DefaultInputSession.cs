namespace MicDJ.Core;

// Persist before touching Windows. A new process can recover after a crash.
public sealed class DefaultInputSession(IDefaultInputs devices, string journalPath)
{
    private readonly InputSessionJournal journal = new(journalPath);

    public bool HasPendingRestore => journal.Exists;

    public void Begin(string target)
    {
        Restore();
        var snapshot = new InputSnapshot(target, DefaultInputRoles.All.Select(devices.Get).ToArray());
        journal.Save(snapshot);
        try
        {
            foreach (int role in DefaultInputRoles.All)
                devices.Set(target, role);
        }
        catch (Exception startError)
        {
            try
            {
                Restore();
            }
            catch (Exception restoreError)
            {
                throw new AggregateException(startError, restoreError);
            }
            throw;
        }
    }

    public void Restore()
    {
        if (!journal.Exists) return;

        var snapshot = journal.Load();
        List<Exception> errors = [];
        foreach (int role in DefaultInputRoles.All)
        {
            try
            {
                RestoreRole(snapshot, role);
            }
            catch (Exception ex)
            {
                errors.Add(ex);
            }
        }

        if (errors.Count != 0)
            throw new AggregateException("Could not restore the microphone. Reconnect the previous device and click Stop again.", errors);

        journal.Delete();
    }

    private void RestoreRole(InputSnapshot snapshot, int role)
    {
        // Respect changes made by the user while MicDJ was running.
        if (devices.Get(role) == snapshot.Target)
            devices.Set(snapshot.Previous[role], role);
    }
}
