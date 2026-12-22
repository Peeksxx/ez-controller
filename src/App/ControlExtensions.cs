namespace EzController.App;

static class ControlExtensions
{
    public static bool TryPost(this Control control, Action work)
    {
        if (control.IsDisposed || !control.IsHandleCreated)
            return false;
        try
        {
            control.BeginInvoke(work);
            return true;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }
}
