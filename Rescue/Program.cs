using System.Windows;
using NovogodniyRabochiyStol.Services;

namespace Winter.Recovery;

static class Program
{
    [STAThread]
    static int Main()
    {
        const string title="Полярис   ·   Возврат обоев";
        try
        {
            using var guard=new Mutex(true,@"Local\NovogodniyRabochiyStol.SingleInstance",out var acquired);
            if(!acquired)
            {
                MessageBox.Show("Сначала выйдите из редактора, включая его значок в трее, и закройте другие окна возврата.",title);
                return 2;
            }
            try
            {
                var service=new DesktopBackgroundService();
                if(!service.HasBackup)
                {
                    MessageBox.Show("Журнал возврата отсутствует. Обои не изменены.",title);
                    return 0;
                }
                if(MessageBox.Show("Восстановить исходные обои из журнала этого пользователя? Текущий фон будет заменён. Если вы меняли его вручную, сначала сохраните свою картинку.",title,
                    MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return 0;
                var result=service.RestoreOriginal(()=>System.Diagnostics.Trace.WriteLine("Восстановление при закрытом редакторе"));
                MessageBox.Show(result.Message,title,MessageBoxButton.OK,result.Success?MessageBoxImage.Information:MessageBoxImage.Warning);
                return result.Success?0:1;
            }
            finally {guard.ReleaseMutex();}
        }
        catch(Exception ex)
        {
            MessageBox.Show("Не удалось завершить восстановление. Сохраните журнал и резервные копии.\n"+ex.Message,title);
            return 1;
        }
    }
}
