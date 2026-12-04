namespace PDFPass.Dialogs;

partial class FrmMessageDialog
{
    private System.Windows.Forms.Panel messageCard = null!;
    private System.Windows.Forms.Panel messageIcon = null!;
    private System.Windows.Forms.Label messageHeading = null!;
    private System.Windows.Forms.TextBox messageText = null!;
    private System.Windows.Forms.FlowLayoutPanel actions = null!;

    private void InitializeComponent()
    {
        messageCard = new System.Windows.Forms.Panel();
        messageIcon = new System.Windows.Forms.Panel();
        messageHeading = new System.Windows.Forms.Label();
        messageText = new System.Windows.Forms.TextBox();
        actions = new System.Windows.Forms.FlowLayoutPanel();
        SuspendLayout();

        messageCard.Name = "messageCard";
        messageCard.TabIndex = 0;
        messageCard.Paint += MessageCardPaint;
        messageCard.Controls.Add(messageIcon);
        messageCard.Controls.Add(messageHeading);
        messageCard.Controls.Add(messageText);

        messageIcon.Name = "messageIcon";
        messageIcon.Paint += MessageIconPaint;
        messageIcon.TabStop = false;

        messageHeading.Name = "messageHeading";
        messageHeading.UseMnemonic = false;
        messageHeading.TabStop = false;

        messageText.BorderStyle = System.Windows.Forms.BorderStyle.None;
        messageText.Multiline = true;
        messageText.Name = "messageText";
        messageText.ReadOnly = true;
        messageText.TabIndex = 0;
        messageText.TabStop = false;

        actions.AutoScroll = true;
        actions.Name = "actions";
        actions.TabIndex = 1;
        actions.TabStop = false;

        AccessibleRole = System.Windows.Forms.AccessibleRole.Dialog;
        AutoScaleDimensions = new System.Drawing.SizeF(96F, 96F);
        AutoScaleMode = System.Windows.Forms.AutoScaleMode.Dpi;
        ClientSize = new System.Drawing.Size(336, 140);
        Controls.Add(actions);
        Controls.Add(messageCard);
        FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FrmMessageDialog";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = System.Windows.Forms.FormStartPosition.Manual;
        ResumeLayout(false);
    }
}
