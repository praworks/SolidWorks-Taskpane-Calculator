using System;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using SolidWorks.Interop.sldworks;
using SolidWorks.Interop.swconst;
using SolidWorks.Interop.swpublished;

namespace SolidWorks.TaskpaneCalculator
{
    [ComVisible(true)]
    [Guid("7C6E7B52-9C3E-45D2-A3B6-7E5E0B9C3F11")] // New GUID for the add-in
    [ProgId("SolidWorksTaskpaneCalculator.Addin")]
    public class SwAddin : ISwAddin
    {
        private ISldWorks _app;
        private int _addinId;
        private TaskpaneView _taskpaneView;
    private UI.CalculatorTaskpane _control;

        public bool ConnectToSW(object ThisSW, int cookie)
        {
            _app = (ISldWorks)ThisSW;
            _addinId = cookie;
            _app.SetAddinCallbackInfo2(0, this, _addinId);

            try
            {
                // Create a Taskpane and host our control
                _taskpaneView = _app.CreateTaskpaneView2(string.Empty, "Calculator");
                _control = new UI.CalculatorTaskpane();
                _taskpaneView.DisplayWindowFromHandlex64(_control.Handle.ToInt64());
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show("Failed to create taskpane: " + ex.Message);
            }

            return true;
        }

        public bool DisconnectFromSW()
        {
            try
            {
                if (_taskpaneView != null)
                {
                    _taskpaneView.DeleteView();
                    Marshal.ReleaseComObject(_taskpaneView);
                    _taskpaneView = null;
                }
            }
            catch { }

            if (_app != null)
            {
                Marshal.ReleaseComObject(_app);
                _app = null;
            }

            return true;
        }

        // COM registration to add required SolidWorks registry entries
        [ComRegisterFunction]
        public static void ComRegister(Type t)
        {
            try
            {
                string addinKey = $"SOFTWARE\\SolidWorks\\Addins\\{{{t.GUID.ToString().ToUpper()}}}";
                using (var rk = Registry.LocalMachine.CreateSubKey(addinKey))
                {
                    rk?.SetValue(null, 1); // Load/visible
                    rk?.SetValue("Title", "Taskpane Calculator");
                    rk?.SetValue("Description", "Simple calculator hosted in a SOLIDWORKS taskpane");
                }

                string startupKey = $"Software\\SolidWorks\\AddInsStartup\\{{{t.GUID.ToString().ToUpper()}}}";
                using (var rkcu = Registry.CurrentUser.CreateSubKey(startupKey))
                {
                    rkcu?.SetValue(null, 1); // Load at startup for current user
                }
            }
            catch (Exception ex)
            {
                System.Windows.Forms.MessageBox.Show("Add-in registration failed: " + ex.Message);
                throw;
            }
        }

        [ComUnregisterFunction]
        public static void ComUnregister(Type t)
        {
            try
            {
                string addinKey = $"SOFTWARE\\SolidWorks\\Addins\\{{{t.GUID.ToString().ToUpper()}}}";
                Registry.LocalMachine.DeleteSubKeyTree(addinKey, false);

                string startupKey = $"Software\\SolidWorks\\AddInsStartup\\{{{t.GUID.ToString().ToUpper()}}}";
                Registry.CurrentUser.DeleteSubKeyTree(startupKey, false);
            }
            catch
            {
                // Ignore errors during unregister
            }
        }
    }
}
