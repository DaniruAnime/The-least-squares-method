using System.Drawing;
using System.Windows.Forms;

namespace LeastSquaresWinForms
{
    public sealed class TextPromptDialog : Form
    {
        private readonly TextBox valueInput;
        public string ValueText { get { return valueInput.Text.Trim(); } }

        public TextPromptDialog(string title, string prompt, string initialValue)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(620, 135);

            Label label = new Label();
            label.Text = prompt;
            label.SetBounds(12, 12, 596, 34);
            Controls.Add(label);

            valueInput = new TextBox();
            valueInput.Text = initialValue ?? string.Empty;
            valueInput.SetBounds(12, 49, 596, 24);
            Controls.Add(valueInput);

            Button ok = new Button();
            ok.Text = "Загрузить";
            ok.DialogResult = DialogResult.OK;
            ok.SetBounds(418, 91, 90, 30);
            Controls.Add(ok);

            Button cancel = new Button();
            cancel.Text = "Отмена";
            cancel.DialogResult = DialogResult.Cancel;
            cancel.SetBounds(518, 91, 90, 30);
            Controls.Add(cancel);

            AcceptButton = ok;
            CancelButton = cancel;
        }
    }
}
