using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace SolidWorks.TaskpaneCalculator.UI
{
    public partial class CalculatorTaskpane : UserControl, IMessageFilter
    {
        #region Modern UI Colors and Fonts
        private static readonly Color _bgColor = Color.FromArgb(32, 32, 32);
        private static readonly Color _displayColor = Color.White;
        private static readonly Color _digitBtnColor = Color.FromArgb(50, 50, 50);
        private static readonly Color _operatorBtnColor = Color.FromArgb(70, 70, 70);
        private static readonly Color _equalsBtnColor = Color.FromArgb(0, 122, 204);
        private static readonly Color _foreColor = Color.White;
        private static readonly Font _btnFont = new Font("Segoe UI", 14F, FontStyle.Bold);
        private static readonly Font _displayFont = new Font("Segoe UI Semibold", 36F, FontStyle.Bold);
        #endregion

        // UI elements we build programmatically (we ignore the old designer fields)
        private Label _display;
        private Label _memoryIndicator;
        private FlowLayoutPanel _memoryPanel;
        private TableLayoutPanel _grid;

        // Calculator engine state
        private string _inputBuffer = "0"; // current number being typed (string to preserve formatting)
        private double? _accumulator = null; // stored value for pending operation
        private string _pendingOp = null; // "+", "-", "×", "÷"
        private double? _lastOperand = null; // for repeated equals
        private string _lastOperator = null; // operator used on last equals
        private double? _memory = null; // memory register
        private bool _isNewEntry = true; // whether next digit starts a new number
        private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

        // Win32 constants for message filtering
        private const int WM_KEYDOWN = 0x0100;

        public CalculatorTaskpane()
        {
            InitializeComponent();
            BuildUi();
            ResetAll();
        }

        #region UI Construction
        private void BuildUi()
        {
            SuspendLayout();
            Controls.Clear();
            Dock = DockStyle.Fill;
            BackColor = _bgColor;

            // Root panel to stack display, memory row, and keypad
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                BackColor = _bgColor
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120));   // display
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));   // memory row
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));   // keypad

            // Display area
            var displayPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(8), BackColor = _bgColor };
            _display = new Label
            {
                Dock = DockStyle.Fill,
                Text = "0",
                TextAlign = ContentAlignment.MiddleRight,
                Font = _displayFont,
                ForeColor = _displayColor
            };
            displayPanel.Controls.Add(_display);
            root.Controls.Add(displayPanel, 0, 0);

            // Memory row
            var memRowPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(6, 0, 6, 0), BackColor = _bgColor };
            _memoryIndicator = new Label
            {
                AutoSize = true,
                Text = "M",
                Visible = false,
                ForeColor = SystemColors.GrayText,
                Dock = DockStyle.Left,
                Padding = new Padding(0, 8, 8, 0)
            };
            _memoryPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(0, 4, 0, 0)
            };

            // Memory buttons: MC MR M+ M- MS
            AddMemButton("MC");
            AddMemButton("MR");
            AddMemButton("M+");
            AddMemButton("M-");
            AddMemButton("MS");

            memRowPanel.Controls.Add(_memoryPanel);
            memRowPanel.Controls.Add(_memoryIndicator);
            root.Controls.Add(memRowPanel, 0, 1);

            // Keypad grid (6 rows x 4 cols)
            _grid = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 6,
                Padding = new Padding(6),
            };
            for (int c = 0; c < 4; c++) _grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
            for (int r = 0; r < 6; r++) _grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / 6f));

            // Rows based on Windows Calculator layout
            // Row 0: %, CE, C, ⌫
            AddBtn("%", 0, 0);
            AddBtn("CE", 1, 0);
            AddBtn("C", 2, 0);
            AddBtn("⌫", 3, 0, name: "Backspace");

            // Row 1: 1/x, x², √, ÷
            AddBtn("1/x", 0, 1);
            AddBtn("x²", 1, 1);
            AddBtn("√", 2, 1);
            AddBtn("÷", 3, 1);

            // Row 2: 7, 8, 9, ×
            AddBtn("7", 0, 2);
            AddBtn("8", 1, 2);
            AddBtn("9", 2, 2);
            AddBtn("×", 3, 2);

            // Row 3: 4, 5, 6, −
            AddBtn("4", 0, 3);
            AddBtn("5", 1, 3);
            AddBtn("6", 2, 3);
            AddBtn("-", 3, 3);

            // Row 4: 1, 2, 3, +
            AddBtn("1", 0, 4);
            AddBtn("2", 1, 4);
            AddBtn("3", 2, 4);
            AddBtn("+", 3, 4);

            // Row 5: ±, 0, ., =
            AddBtn("±", 0, 5);
            AddBtn("0", 1, 5);
            AddBtn(_culture.NumberFormat.NumberDecimalSeparator, 2, 5, name: "Dec");
            AddBtn("=", 3, 5);

            root.Controls.Add(_grid, 0, 2);

            Controls.Add(root);
            ResumeLayout();
        }

        private void AddMemButton(string text)
        {
            var btn = new Button
            {
                Text = text,
                AutoSize = false,
                Size = new Size(45, 28),
                Margin = new Padding(2, 0, 2, 0),
                Tag = text,
                Font = new Font("Segoe UI", 9F),
                FlatStyle = FlatStyle.Flat,
                ForeColor = _foreColor,
                BackColor = _operatorBtnColor
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += OnMemoryButtonClick;
            _memoryPanel.Controls.Add(btn);
        }

        private void AddBtn(string text, int col, int row, int colSpan = 1, int rowSpan = 1, string name = null)
        {
            var btn = new Button
            {
                Text = text,
                Dock = DockStyle.Fill,
                Margin = new Padding(2),
                Tag = text,
                Name = name ?? ("btn_" + text),
                FlatStyle = FlatStyle.Flat,
                Font = _btnFont,
                ForeColor = _foreColor
            };

            // Set button color based on its function
            if ("0123456789.,".Contains(text))
            {
                btn.BackColor = _digitBtnColor;
            }
            else if (text == "=")
            {
                btn.BackColor = _equalsBtnColor;
            }
            else
            {
                btn.BackColor = _operatorBtnColor;
            }

            btn.FlatAppearance.BorderSize = 0;
            btn.Click += OnButtonClick;
            _grid.Controls.Add(btn, col, row);
            if (colSpan > 1 || rowSpan > 1)
            {
                _grid.SetColumnSpan(btn, colSpan);
                _grid.SetRowSpan(btn, rowSpan);
            }
        }
        #endregion

        #region Keyboard Input

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg == WM_KEYDOWN)
            {
                // Only process keys if our control or one of its children has focus.
                // This is crucial to avoid interfering with the main SolidWorks application.
                if (!this.ContainsFocus)
                {
                    return false;
                }

                Keys keyData = (Keys)m.WParam;
                string cmd = null;
                switch (keyData)
                {
                    // Digits
                    case Keys.D0: case Keys.NumPad0: cmd = "0"; break;
                    case Keys.D1: case Keys.NumPad1: cmd = "1"; break;
                    case Keys.D2: case Keys.NumPad2: cmd = "2"; break;
                    case Keys.D3: case Keys.NumPad3: cmd = "3"; break;
                    case Keys.D4: case Keys.NumPad4: cmd = "4"; break;
                    case Keys.D5: case Keys.NumPad5: cmd = "5"; break;
                    case Keys.D6: case Keys.NumPad6: cmd = "6"; break;
                    case Keys.D7: case Keys.NumPad7: cmd = "7"; break;
                    case Keys.D8: case Keys.NumPad8: cmd = "8"; break;
                    case Keys.D9: case Keys.NumPad9: cmd = "9"; break;

                    // Operators
                    case Keys.Add: cmd = "+"; break;
                    case Keys.Subtract: cmd = "-"; break;
                    case Keys.Multiply: cmd = "×"; break;
                    case Keys.Divide: cmd = "÷"; break;

                    // Decimal
                    case Keys.Decimal: cmd = _culture.NumberFormat.NumberDecimalSeparator; break;

                    // Equals
                    case Keys.Enter: cmd = "="; break;

                    // Backspace & Clear
                    case Keys.Back: cmd = "⌫"; break;
                    case Keys.Delete: cmd = "CE"; break;
                    case Keys.Escape: cmd = "C"; break;
                }

                if (cmd != null)
                {
                    var button = FindButtonByTag(cmd);
                    button?.PerformClick();
                    return true; // Message handled, don't process further.
                }
            }
            return false; // Message not handled.
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Application.AddMessageFilter(this);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                Application.RemoveMessageFilter(this);
                if (components != null)
                {
                    components.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        private Button FindButtonByTag(string tag)
        {
            // Search keypad buttons
            foreach (Control c in _grid.Controls)
            {
                if (c is Button btn && (string)btn.Tag == tag)
                {
                    return btn;
                }
            }
            // Search memory buttons
            foreach (Control c in _memoryPanel.Controls)
            {
                if (c is Button btn && (string)btn.Tag == tag)
                {
                    return btn;
                }
            }
            return null;
        }

        #endregion

        #region Engine and Events
        private void OnMemoryButtonClick(object sender, EventArgs e)
        {
            if (sender is Button b)
            {
                var cmd = (string)b.Tag;
                var current = ParseDisplay();
                switch (cmd)
                {
                    case "MC": _memory = null; UpdateMemoryIndicator(); break;
                    case "MR": if (_memory.HasValue) { _inputBuffer = FormatNumber(_memory.Value); _isNewEntry = true; UpdateDisplay(); } break;
                    case "MS": _memory = current; UpdateMemoryIndicator(); break;
                    case "M+": _memory = (_memory ?? 0) + current; UpdateMemoryIndicator(); break;
                    case "M-": _memory = (_memory ?? 0) - current; UpdateMemoryIndicator(); break;
                }
            }
        }

        private void OnButtonClick(object sender, EventArgs e)
        {
            var b = sender as Button;
            if (b == null) return;
            var cmd = (string)b.Tag;

            if (double.IsNaN(ParseDisplay()) || double.IsInfinity(ParseDisplay()))
            {
                // If we were in an error, reset on any non-clear numeric input
                if (char.IsDigit(cmd.Length > 0 ? cmd[0] : '\0'))
                    ResetAll();
            }

            switch (cmd)
            {
                // Digits
                case "0": case "1": case "2": case "3": case "4":
                case "5": case "6": case "7": case "8": case "9":
                    EnterDigit(cmd[0]);
                    break;

                // Decimal
                case ".":
                case ",":
                    EnterDecimal();
                    break;

                // Unary functions
                case "±": ToggleSign(); break;
                case "%": Percent(); break;
                case "1/x": Reciprocal(); break;
                case "x²": Square(); break;
                case "√": Sqrt(); break;

                // Clear/backspace
                case "CE": ClearEntry(); break;
                case "C": ResetAll(); break;
                case "⌫": Backspace(); break;

                // Operators
                case "+": case "-": case "×": case "÷":
                    SetOperator(cmd);
                    break;

                // Equals
                case "=":
                    EqualsOp();
                    break;
            }
        }

        private void EnterDigit(char d)
        {
            if (_isNewEntry || _inputBuffer == "0")
                _inputBuffer = d.ToString();
            else
                _inputBuffer += d;
            _isNewEntry = false;
            UpdateDisplay();
        }

        private void EnterDecimal()
        {
            string dec = _culture.NumberFormat.NumberDecimalSeparator;
            if (_isNewEntry)
            {
                _inputBuffer = "0" + dec;
                _isNewEntry = false;
            }
            else if (!_inputBuffer.Contains(dec))
            {
                _inputBuffer += dec;
            }
            UpdateDisplay();
        }

        private void ToggleSign()
        {
            if (_inputBuffer.StartsWith("-")) _inputBuffer = _inputBuffer.Substring(1);
            else if (_inputBuffer != "0") _inputBuffer = "-" + _inputBuffer;
            UpdateDisplay();
        }

        private void Percent()
        {
            try
            {
                var current = ParseDisplay();
                double val;
                if (_accumulator.HasValue && !string.IsNullOrEmpty(_pendingOp))
                    val = _accumulator.Value * current / 100.0;
                else
                    val = current / 100.0;
                _inputBuffer = FormatNumber(val);
                _isNewEntry = true;
                UpdateDisplay();
            }
            catch { ShowError(); }
        }

        private void Reciprocal()
        {
            var x = ParseDisplay();
            if (x == 0) { ShowError("Cannot divide by zero"); return; }
            _inputBuffer = FormatNumber(1.0 / x);
            _isNewEntry = true;
            UpdateDisplay();
        }

        private void Square()
        {
            var x = ParseDisplay();
            _inputBuffer = FormatNumber(x * x);
            _isNewEntry = true;
            UpdateDisplay();
        }

        private void Sqrt()
        {
            var x = ParseDisplay();
            if (x < 0) { ShowError("Invalid input"); return; }
            _inputBuffer = FormatNumber(Math.Sqrt(x));
            _isNewEntry = true;
            UpdateDisplay();
        }

        private void ClearEntry()
        {
            _inputBuffer = "0";
            _isNewEntry = true;
            UpdateDisplay();
        }

        private void ResetAll()
        {
            _inputBuffer = "0";
            _accumulator = null;
            _pendingOp = null;
            _lastOperand = null;
            _isNewEntry = true;
            UpdateDisplay();
        }

        private void Backspace()
        {
            if (_isNewEntry) return;
            string dec = _culture.NumberFormat.NumberDecimalSeparator;
            if (_inputBuffer.Length > 1)
                _inputBuffer = _inputBuffer.Substring(0, _inputBuffer.Length - 1);
            else
                _inputBuffer = "0";
            // Avoid leaving trailing decimal separator only
            if (_inputBuffer == "-" || _inputBuffer.EndsWith(dec))
            {
                _inputBuffer = _inputBuffer.TrimEnd(dec[0]);
                if (_inputBuffer == "" || _inputBuffer == "-") _inputBuffer = "0";
            }
            UpdateDisplay();
        }

        private void SetOperator(string op)
        {
            try
            {
                var current = ParseDisplay();
                if (_accumulator.HasValue && !string.IsNullOrEmpty(_pendingOp) && !_isNewEntry)
                {
                    // Chain operations
                    _accumulator = Compute(_accumulator.Value, current, _pendingOp);
                    _inputBuffer = FormatNumber(_accumulator.Value);
                }
                else if (!_accumulator.HasValue)
                {
                    _accumulator = current;
                }
                _pendingOp = op;
                _isNewEntry = true;
                _lastOperand = null; // reset repeated equals context
                _lastOperator = null;
                UpdateDisplay();
            }
            catch { ShowError(); }
        }

        private void EqualsOp()
        {
            try
            {
                if (_pendingOp == null)
                {
                    // Repeat last equals if we have one
                    if (_lastOperand.HasValue && !string.IsNullOrEmpty(_lastOperator))
                    {
                        var current = ParseDisplay();
                        var res = Compute(current, _lastOperand.Value, _lastOperator);
                        _inputBuffer = FormatNumber(res);
                        _accumulator = res;
                    }
                    _isNewEntry = true;
                    UpdateDisplay();
                    return;
                }

                var rhs = ParseDisplay();
                if (!_accumulator.HasValue)
                    _accumulator = 0;

                var result = Compute(_accumulator.Value, rhs, _pendingOp);
                _inputBuffer = FormatNumber(result);
                _accumulator = result;
                _lastOperand = rhs;
                _lastOperator = _pendingOp;
                _isNewEntry = true;
                _pendingOp = null; // we'll rely on _lastOperator and _lastOperand for repeats
                UpdateDisplay();
            }
            catch (DivideByZeroException)
            {
                ShowError("Cannot divide by zero");
            }
            catch { ShowError(); }
        }

        private double Compute(double a, double rhs, string op)
        {
            switch (op)
            {
                case "+": return a + rhs;
                case "-": return a - rhs;
                case "×": return a * rhs;
                case "÷":
                    if (rhs == 0) throw new DivideByZeroException();
                    return a / rhs;
                default: return rhs;
            }
        }

        private double ParseDisplay()
        {
            var styles = NumberStyles.Float | NumberStyles.AllowThousands;
            if (double.TryParse(_inputBuffer, styles, _culture, out var d)) return d;
            // Try invariant as fallback
            if (double.TryParse(_inputBuffer, styles, CultureInfo.InvariantCulture, out d)) return d;
            return double.NaN;
        }

        private string FormatNumber(double value)
        {
            // Use up to 12 significant digits similar to Windows calc general format
            return value.ToString("G12", _culture);
        }

        private void UpdateDisplay()
        {
            _display.Text = _inputBuffer;
        }

        private void UpdateMemoryIndicator()
        {
            _memoryIndicator.Visible = _memory.HasValue && _memory.Value != 0;
        }

        private void ShowError(string message = "Error")
        {
            _inputBuffer = message;
            _accumulator = null;
            _pendingOp = null;
            _isNewEntry = true;
            _lastOperand = null;
            UpdateDisplay();
        }
        #endregion
    }
}
