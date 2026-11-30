using System;
using System.Linq;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Windows.Forms;

namespace YMH219_SpeechApp
{
    public partial class Form1 : Form
    {
        private SpeechSynthesizer _synthesizer;
        private SpeechRecognitionEngine _recognizer;
        private bool _isListening = false;

        private Label _lblDurum;
        private RichTextBox _rtbMetin;
        private RichTextBox _rtbSonuc;
        private Button _btnBaslat;
        private Button _btnDurdur;
        private Button _btnTemizle;
        private Button _btnDinle;

        public Form1()
        {
            InitializeComponent();
            BindControls();
            InitializeSpeech();
            WireEvents();
        }

        private void BindControls()
        {
            _lblDurum = Controls.OfType<Label>().FirstOrDefault();

            var richBoxes = Controls.OfType<RichTextBox>().OrderBy(c => c.Top).ToList();
            _rtbMetin = richBoxes.ElementAtOrDefault(0);
            _rtbSonuc = richBoxes.ElementAtOrDefault(1);

            var buttons = Controls.OfType<Button>().ToList();
            _btnBaslat = buttons.FirstOrDefault(b => b.Text.Trim().Equals("Başlat", StringComparison.OrdinalIgnoreCase));
            _btnDurdur = buttons.FirstOrDefault(b => b.Text.Trim().Equals("Durdur", StringComparison.OrdinalIgnoreCase));
            _btnTemizle = buttons.FirstOrDefault(b => b.Text.Trim().Equals("Temizle", StringComparison.OrdinalIgnoreCase));
            _btnDinle = buttons.FirstOrDefault(b => b.Text.Trim().Equals("Dinle", StringComparison.OrdinalIgnoreCase));
        }

        private void InitializeSpeech()
        {
            _synthesizer = new SpeechSynthesizer();
            _synthesizer.SetOutputToDefaultAudioDevice();
            _synthesizer.SpeakCompleted += Synthesizer_SpeakCompleted;

            try
            {
                _recognizer = new SpeechRecognitionEngine();
                _recognizer.LoadGrammar(new DictationGrammar());
                _recognizer.SetInputToDefaultAudioDevice();
                _recognizer.SpeechRecognized += Recognizer_SpeechRecognized;
                _recognizer.RecognizeCompleted += Recognizer_RecognizeCompleted;
            }
            catch (Exception ex)
            {
                SetStatus("Mikrofon/Tanıma hazır değil: " + ex.Message);
            }
        }

        private void WireEvents()
        {
            if (_btnBaslat != null) _btnBaslat.Click += BtnBaslat_Click;
            if (_btnDurdur != null) _btnDurdur.Click += BtnDurdur_Click;
            if (_btnTemizle != null) _btnTemizle.Click += BtnTemizle_Click;
            if (_btnDinle != null) _btnDinle.Click += BtnDinle_Click;
        }

        private void BtnBaslat_Click(object sender, EventArgs e)
        {
            if (_rtbMetin == null || string.IsNullOrWhiteSpace(_rtbMetin.Text))
            {
                SetStatus("Lütfen okunacak bir metin girin.");
                return;
            }

            _synthesizer.SpeakAsyncCancelAll();
            _synthesizer.SpeakAsync(_rtbMetin.Text);
            SetStatus("Okunuyor...");
        }

        private void BtnDurdur_Click(object sender, EventArgs e)
        {
            _synthesizer.SpeakAsyncCancelAll();
            SetStatus("Durduruldu");
        }

        private void BtnTemizle_Click(object sender, EventArgs e)
        {
            _synthesizer.SpeakAsyncCancelAll();
            if (_rtbMetin != null) _rtbMetin.Clear();
            if (_rtbSonuc != null) _rtbSonuc.Clear();
            SetStatus("Temizlendi");
        }

        private void BtnDinle_Click(object sender, EventArgs e)
        {
            if (_recognizer == null)
            {
                SetStatus("Konuşma tanıma motoru başlatılamadı.");
                return;
            }

            if (!_isListening)
            {
                try
                {
                    _recognizer.RecognizeAsync(RecognizeMode.Multiple);
                    _isListening = true;
                    if (_btnDinle != null) _btnDinle.Text = "Durdur Dinlemeyi";
                    SetStatus("Dinleniyor...");
                }
                catch (Exception ex)
                {
                    SetStatus("Dinleme başlatılamadı: " + ex.Message);
                }
            }
            else
            {
                _recognizer.RecognizeAsyncStop();
                _isListening = false;
                if (_btnDinle != null) _btnDinle.Text = "Dinle";
                SetStatus("Hazır");
            }
        }

        private void Recognizer_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            if (e.Result == null || string.IsNullOrWhiteSpace(e.Result.Text))
                return;

            if (InvokeRequired)
            {
                Invoke(new Action(() => Recognizer_SpeechRecognized(sender, e)));
                return;
            }

            if (_rtbSonuc != null)
            {
                if (!string.IsNullOrEmpty(_rtbSonuc.Text))
                    _rtbSonuc.AppendText(Environment.NewLine);

                _rtbSonuc.AppendText(e.Result.Text);
            }
        }

        private void Recognizer_RecognizeCompleted(object sender, RecognizeCompletedEventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => Recognizer_RecognizeCompleted(sender, e)));
                return;
            }

            _isListening = false;
            if (_btnDinle != null) _btnDinle.Text = "Dinle";
            SetStatus("Hazır");
        }

        private void Synthesizer_SpeakCompleted(object sender, SpeakCompletedEventArgs e)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => Synthesizer_SpeakCompleted(sender, e)));
                return;
            }

            if (!e.Cancelled)
            {
                SetStatus("Hazır");
            }
        }

        private void SetStatus(string message)
        {
            if (_lblDurum != null)
            {
                _lblDurum.Text = "Durum : " + message;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _synthesizer?.Dispose();
            if (_recognizer != null)
            {
                if (_isListening)
                {
                    try { _recognizer.RecognizeAsyncStop(); } catch { }
                }
                _recognizer.Dispose();
            }
            base.OnFormClosing(e);
        }
    }
}