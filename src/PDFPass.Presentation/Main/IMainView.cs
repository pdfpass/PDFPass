namespace PDFPass.Main
{
    public interface IMainView
    {
        // Properties
        string InputFile { get; set; }
        string OutputFile { get; set; }
        string UserPassword { get; set; }
        string? OwnerPassword { get; set; }
        bool WatermarkEnabled { get; set; }
        int WatermarkOpacityPercent { get; }
        string WatermarkText { get; set; }
        bool LockOnStart { get; set; }

        void SetStatus(string message);
        void SetBusy(bool isBusy) { }
        void UpdateView(bool isInputLocked);
        void Close();
    }
}
