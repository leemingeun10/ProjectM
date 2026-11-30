using System;
using Game.Client.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Online
{
    // "계정 만들기" / "로그인": username and password fields, a message line for what is wrong,
    // and 확인 / 취소. The password lives only in the input field until it is handed to the SDK;
    // the field is cleared right after every attempt.
    public sealed class AccountFormPopup : MonoBehaviour
    {
        private const float FieldHeight = 110f;

        private InkPopup popup;
        private TMP_InputField usernameField;
        private TMP_InputField passwordField;
        private TextMeshProUGUI message;
        private Button okButton;
        private Button cancelButton;
        private bool creating;
        private bool busy;

        // Raised after a successful create or sign-in.
        public event Action<AccountResult> Succeeded;

        public bool IsOpen => popup != null && popup.IsOpen;
        public bool IsBusy => busy;
        public string Message => message != null ? message.text : "";

        public static AccountFormPopup Create(Transform parent)
        {
            InkPopup popup = InkPopup.Create(parent, "AccountForm");
            var form = popup.gameObject.AddComponent<AccountFormPopup>();
            form.popup = popup;
            form.Build();
            return form;
        }

        private void Build()
        {
            RectTransform extra = popup.Extra;
            var layout = extra.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandHeight = false;
            layout.spacing = 18f;
            usernameField = Field(extra, "Username", "아이디", password: false);
            passwordField = Field(extra, "Password", "비밀번호", password: true);

            message = UiKit.Label(extra, "Message", "", 30, InkTheme.VermilionDeep, UiFace.Body, TextAlignmentOptions.TopLeft);
            message.textWrappingMode = TextWrappingModes.Normal;
            message.gameObject.AddComponent<LayoutElement>().preferredHeight = 90f;

            RectTransform row = UiKit.Rect(extra, "Buttons");
            var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 24f;
            h.childControlWidth = true;
            h.childControlHeight = true;
            h.childForceExpandWidth = true;
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = UiKit.MinTouch;
            cancelButton = UiKit.Button(row, "Cancel", "취소", UiButtonKind.Secondary, Close, 40f);
            okButton = UiKit.Button(row, "Ok", "확인", UiButtonKind.Primary, Submit, 40f);
            popup.SetExtraHeight(FieldHeight * 2f + 90f + UiKit.MinTouch + 18f * 3f);
        }

        private static TMP_InputField Field(RectTransform parent, string name, string placeholder, bool password)
        {
            Image back = UiKit.Image(parent, name, InkTheme.HanjiShade, raycast: true);
            back.gameObject.AddComponent<LayoutElement>().preferredHeight = FieldHeight;
            RectTransform area = UiKit.Rect(back.rectTransform, "TextArea");
            UiKit.Stretch(area, 28f, 8f, 28f, 8f);
            area.gameObject.AddComponent<RectMask2D>();
            TextMeshProUGUI hint = UiKit.Label(area, "Placeholder", placeholder, 36, InkTheme.InkSoft, UiFace.Body, TextAlignmentOptions.MidlineLeft);
            UiKit.Stretch(hint.rectTransform);
            TextMeshProUGUI text = UiKit.Label(area, "Text", "", 36, InkTheme.TextDark, UiFace.Body, TextAlignmentOptions.MidlineLeft);
            UiKit.Stretch(text.rectTransform);

            var input = back.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = area;
            input.textComponent = text;
            input.placeholder = hint;
            input.targetGraphic = back;
            input.fontAsset = text.font;
            input.pointSize = 36;
            input.lineType = TMP_InputField.LineType.SingleLine;
            input.contentType = password ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            input.characterLimit = password ? AccountRules.PasswordMax : AccountRules.UsernameMax;
            input.richText = false;
            return input;
        }

        public void Open(bool create)
        {
            creating = create;
            usernameField.text = "";
            passwordField.text = "";
            message.text = "";
            string body = create
                ? "지금까지의 게스트 진행을 이 아이디에 연결합니다. 다른 기기에서 같은 아이디로 로그인하면 이어서 할 수 있습니다.\n"
                  + "<size=28>아이디 3~20자 (영문, 숫자, . - @ _)\n비밀번호 8~30자 (대문자, 소문자, 숫자, 기호를 하나 이상)</size>"
                : "다른 기기에서 만든 아이디로 로그인합니다. 이 기기의 진행은 줄어들지 않게 계정의 진행과 합쳐집니다.";
            popup.Show(create ? "계정 만들기" : "로그인", body);
            SetBusy(false);
        }

        // For checks: what typing into the fields and pressing 확인 would do.
        public void Fill(string username, string password)
        {
            usernameField.text = username;
            passwordField.text = password;
        }

        public async void Submit()
        {
            if (busy)
                return;
            SetBusy(true);
            message.text = "처리 중…";
            string username = usernameField.text.Trim();
            string password = passwordField.text;
            AccountResult result = creating
                ? await AccountService.CreateAsync(username, password)
                : await AccountService.SignInAsync(username, password);
            password = null;
            if (this == null)
                return;
            passwordField.text = "";
            SetBusy(false);
            if (result.Ok)
            {
                message.text = "";
                popup.Hide();
                Succeeded?.Invoke(result);
                return;
            }
            message.text = result.Message;
        }

        public void Close()
        {
            if (busy)
                return;
            passwordField.text = "";
            popup.Hide();
        }

        private void SetBusy(bool value)
        {
            busy = value;
            okButton.interactable = !value;
            cancelButton.interactable = !value;
        }
    }
}
