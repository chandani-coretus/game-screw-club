// Screw Club - Account window (Settings > Account): optional sign-in with Apple (iPhone), Google (Android and
// iPhone) or an emailed 6-digit code.
// Play never needs an account. Signing in turns on cloud save and leaderboards (BlueFeral Game Platform).

using ScrewClub.Game;
using ScrewClub.Services.Online;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    public sealed class AccountPopup : Popup
    {
        private GameRoot R;
        private TextMeshProUGUI _status;
        private TMP_InputField _email, _code;
        private WoodButton _send, _signIn, _signOut, _back, _google, _apple;
        private TextMeshProUGUI _or;
        private bool _busy, _codeSent, _hasApple, _hasGoogle;
        private float _emailY;

        private PlatformAccount Account { get { return R.Online != null ? R.Online.Account : null; } }

        public void Build(GameRoot root)
        {
            R = root;
            _hasApple = NativeSignIn.AppleAvailable;
            _hasGoogle = NativeSignIn.GoogleAvailable;
            int socials = (_hasApple ? 1 : 0) + (_hasGoogle ? 1 : 0);
            BuildFrame(860, 1060 + socials * 170 + (socials > 0 ? 70 : 0), "Account");

            WoodButton close = UIKit.Button(Panel, "Close", "round_red", null, "close", 120, 125, delegate { Close(); });
            UIKit.Place((RectTransform)close.transform, 1, 1, -40, -40, 120, 125);

            _status = UIKit.Text(Panel, "Status", "", 40, TextStyle.Plain, Palette.Ink);
            UIKit.Place(_status.rectTransform, 0.5f, 1, 0, -250, 680, 150);
            _status.enableAutoSizing = true; _status.fontSizeMin = 28; _status.fontSizeMax = 40;

            // Apple asks for its button to be at least as prominent as the others: it comes first on iPhone.
            float y = -410;
            if (_hasApple)
            {
                _apple = UIKit.Button(Panel, "Apple", "blue", "Continue with Apple", null, 640, 150, ContinueApple);
                _apple.Background.color = new Color(0.16f, 0.16f, 0.18f, 1f); // Apple's buttons are black or white
                UIKit.Place((RectTransform)_apple.transform, 0.5f, 1, 0, y, 640, 150);
                y -= 170;
            }
            if (_hasGoogle)
            {
                _google = UIKit.Button(Panel, "Google", "blue", "Continue with Google", null, 640, 150, ContinueGoogle);
                UIKit.Place((RectTransform)_google.transform, 0.5f, 1, 0, y, 640, 150);
                y -= 170;
            }
            if (socials > 0)
            {
                _or = UIKit.Text(Panel, "Or", "or use your email", 34, TextStyle.Plain, new Color32(140, 98, 60, 255));
                UIKit.Place(_or.rectTransform, 0.5f, 1, 0, y + 30, 600, 50);
                y -= 70;
            }
            _emailY = y - 20;

            _email = Field("Email", "your@email.com", _emailY, TMP_InputField.ContentType.EmailAddress, 254);
            _code = Field("Code", "6-digit code", -410, TMP_InputField.ContentType.IntegerNumber, 8);

            _send = UIKit.Button(Panel, "Send", "green", "Send Code", null, 520, 150, SendCode);
            UIKit.Place((RectTransform)_send.transform, 0.5f, 1, 0, _emailY - 170, 520, 150);
            _signIn = UIKit.Button(Panel, "SignIn", "green", "Sign In", "check", 520, 160, VerifyCode);
            UIKit.Place((RectTransform)_signIn.transform, 0.5f, 1, 0, -590, 520, 160);
            _back = UIKit.Button(Panel, "OtherEmail", "wood", "Back", null, 420, 130, delegate { _codeSent = false; Refresh(""); });
            UIKit.Place((RectTransform)_back.transform, 0.5f, 1, 0, -760, 420, 130);
            _signOut = UIKit.Button(Panel, "SignOut", "orange", "Sign Out", null, 520, 160, SignOut);
            UIKit.Place((RectTransform)_signOut.transform, 0.5f, 1, 0, -500, 520, 160);
        }

        private TMP_InputField Field(string name, string placeholder, float y, TMP_InputField.ContentType type, int limit)
        {
            Image bg = UIKit.Image(Panel, name + "Field", "counter_pill", true);
            bg.preserveAspect = false;
            UIKit.Place(bg.rectTransform, 0.5f, 1, 0, y, 640, 120);
            RectTransform area = UIKit.Stretch(UIKit.Rect(bg.rectTransform, "TextArea"));
            area.offsetMin = new Vector2(40, 10);
            area.offsetMax = new Vector2(-40, -10);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI ph = UIKit.Text(area, "Placeholder", placeholder, 44, TextStyle.Plain, new Color(1, 1, 1, 0.55f));
            UIKit.Stretch(ph.rectTransform);
            UIKit.Wrap(ph, false);
            TextMeshProUGUI txt = UIKit.Text(area, "Text", "", 44, TextStyle.Plain, Color.white);
            UIKit.Stretch(txt.rectTransform);
            UIKit.Wrap(txt, false);
            txt.raycastTarget = false;

            TMP_InputField f = bg.gameObject.AddComponent<TMP_InputField>();
            f.textViewport = area;
            f.textComponent = txt;
            f.placeholder = ph;
            f.targetGraphic = bg;
            f.contentType = type;
            f.characterLimit = limit;
            f.lineType = TMP_InputField.LineType.SingleLine;
            f.pointSize = 44;
            return f;
        }

        public override void Open()
        {
            _busy = false;
            Refresh("");
            base.Open();
        }

        private void Refresh(string message)
        {
            PlatformAccount a = Account;
            bool signedIn = a != null && a.SignedIn;
            _email.gameObject.SetActive(!signedIn && !_codeSent);
            _code.gameObject.SetActive(!signedIn && _codeSent);
            _send.gameObject.SetActive(!signedIn && !_codeSent);
            _signIn.gameObject.SetActive(!signedIn && _codeSent);
            _back.gameObject.SetActive(!signedIn && _codeSent);
            _signOut.gameObject.SetActive(signedIn);
            bool start = !signedIn && !_codeSent;
            if (_google != null) _google.gameObject.SetActive(start);
            if (_apple != null) _apple.gameObject.SetActive(start);
            if (_or != null) _or.gameObject.SetActive(start);

            if (!string.IsNullOrEmpty(message)) _status.text = message;
            else if (signedIn) _status.text = "Signed in as\n" + (string.IsNullOrEmpty(a.Email) ? a.DisplayName : a.Email) + "\nYour progress is saved online.";
            else if (_codeSent) _status.text = "Enter the code we emailed to\n" + _email.text.Trim();
            else _status.text = "Sign in to save your progress online\nand join the leaderboards.";
        }

        private void SendCode()
        {
            if (_busy || Account == null) return;
            string email = _email.text.Trim();
            if (email.Length < 5 || email.IndexOf('@') < 1 || email.IndexOf('.') < 0) { Refresh("Please enter a valid email."); return; }
            _busy = true;
            _status.text = "Sending...";
            Account.RequestCode(email, delegate (bool ok, string msg)
            {
                _busy = false;
                if (this == null) return;
                if (ok) { _codeSent = true; _code.text = ""; }
                Refresh(ok ? "" : msg);
            });
        }

        private void VerifyCode()
        {
            if (_busy || Account == null) return;
            string code = _code.text.Trim();
            if (code.Length < 4) { Refresh("Please enter the code from the email."); return; }
            _busy = true;
            _status.text = "Signing in...";
            Account.VerifyCode(_email.text.Trim(), code, delegate (bool ok, string msg)
            {
                _busy = false;
                if (this == null) return;
                if (ok)
                {
                    _codeSent = false;
                    R.Online.CheckCloud(); // pick up (or upload) cloud progress right away
                }
                Refresh(ok ? "" : msg);
            });
        }

        private void ContinueGoogle()
        {
            if (_busy || Account == null) return;
            _busy = true;
            _status.text = "Opening Google...";
            Account.ContinueWithGoogle(Signed);
        }

        private void ContinueApple()
        {
            if (_busy || Account == null) return;
            _busy = true;
            _status.text = "Opening Apple...";
            Account.ContinueWithApple(Signed);
        }

        // shared end of every sign-in: message "" = the player cancelled, just go back to the choices
        private void Signed(bool ok, string msg)
        {
            _busy = false;
            if (this == null) return;
            if (ok) { _codeSent = false; R.Online.CheckCloud(); }
            Refresh(ok ? "" : msg);
        }

        private void SignOut()
        {
            if (_busy || Account == null) return;
            _busy = true;
            Account.SignOut(delegate
            {
                _busy = false;
                if (this == null) return;
                Refresh("Signed out. Your progress stays on this phone.");
            });
        }
    }
}
