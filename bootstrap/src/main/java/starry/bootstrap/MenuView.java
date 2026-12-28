package starry.bootstrap;

import android.annotation.SuppressLint;
import android.app.Activity;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.graphics.Typeface;
import android.os.Build;
import android.text.SpannableStringBuilder;
import android.text.Spanned;
import android.text.style.ForegroundColorSpan;
import android.view.Gravity;
import android.view.KeyEvent;
import android.view.View;
import android.view.WindowInsets;
import android.widget.Button;
import android.widget.FrameLayout;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

/** The star button and the panel it opens. */
@SuppressLint({"ViewConstructor", "SetTextI18n"})
final class MenuView extends FrameLayout {

    private static final int MAX_PANEL_WIDTH = 460;

    private final Activity activity;
    private final MenuButton button;
    private final Draggable buttonPlace;
    private final ModButtons modButtons;
    private final LinearLayout panel;
    private final ScrollView modsPage;
    private final LinearLayout mods;
    private final ScrollView logPage;
    private final TextView log;
    private final Button modsTab;
    private final Button logTab;

    private View focusBeforeOpening;
    /** Gives the back button back to the game. */
    private Runnable backButton;
    private boolean buttonHidden;

    MenuView(Activity activity) {
        super(activity);
        this.activity = activity;

        modButtons = new ModButtons(activity);
        addView(modButtons, new LayoutParams(LayoutParams.MATCH_PARENT, LayoutParams.MATCH_PARENT));

        button = new MenuButton(activity);
        buttonPlace = new Draggable(button, "", Draggable.Start.ANY_MOVE);
        button.setOnClickListener(view -> open());
        addView(button, new LayoutParams(dp(52), dp(52)));

        panel = column();
        panel.setBackgroundColor(Style.BACKGROUND);
        panel.setPadding(dp(16), dp(12), dp(16), 0);
        panel.setClickable(true);
        addView(panel, new LayoutParams(dp(MAX_PANEL_WIDTH), LayoutParams.MATCH_PARENT, Gravity.END));

        LinearLayout bar = new LinearLayout(activity);
        bar.setGravity(Gravity.CENTER_VERTICAL);
        modsTab = Style.button(activity, "Mods", () -> select(false));
        logTab = Style.button(activity, "Log", () -> select(true));
        bar.addView(modsTab);
        addAfterGap(bar, logTab);
        bar.addView(new View(activity), new LinearLayout.LayoutParams(0, 1, 1));
        bar.addView(Style.button(activity, "Close", this::close));
        panel.addView(bar);

        mods = column();
        modsPage = page(mods);
        log = Style.text(activity, "", 12, Style.TEXT_MUTED);
        log.setTypeface(Typeface.MONOSPACE);
        LinearLayout logContent = column();
        logContent.addView(Style.button(activity, "Copy log", this::copyLog),
                new LinearLayout.LayoutParams(LayoutParams.WRAP_CONTENT, LayoutParams.WRAP_CONTENT));
        logContent.addView(log, spaced(8));
        logPage = page(logContent);

        Style.show(panel, false);
        setFocusableInTouchMode(true);
        setClickable(false);
    }

    void setButtonHidden(boolean hidden) {
        buttonHidden = hidden;
        Style.show(button, !hidden && !isOpen());
    }

    void showButtons(JSONArray buttons) throws JSONException {
        modButtons.show(buttons);
    }

    void show(JSONObject content) throws JSONException {
        mods.removeAllViews();
        if (!content.isNull("notice")) {
            mods.addView(Style.text(activity, content.getString("notice"), 15, Style.WARNING), spaced(0));
        }
        if (content.getBoolean("canRetry")) {
            mods.addView(Style.button(activity, "Turn mods on again", () -> request(message("retry"))), spaced(10));
        }
        JSONArray list = content.getJSONArray("mods");
        if (list.length() == 0) {
            mods.addView(Style.text(activity, "No mods", 15, Style.TEXT_MUTED), spaced(0));
        }
        for (int i = 0; i < list.length(); i++) {
            addMod(list.getJSONObject(i));
        }
        JSONArray otherSettings = content.getJSONArray("settings");
        if (otherSettings.length() > 0) {
            mods.addView(Style.heading(activity, "Other settings"), spaced(24));
            addSettings(otherSettings);
        }
        TextView version = Style.text(activity, "StarryLoader " + content.getString("version"), 13, Style.TEXT_MUTED);
        mods.addView(version, spaced(28));
        showLog(content.getJSONArray("log"));
    }

    private void addMod(JSONObject mod) throws JSONException {
        String id = mod.getString("id");
        LinearLayout row = new LinearLayout(activity);
        row.setGravity(Gravity.CENTER_VERTICAL);
        LinearLayout texts = column();
        texts.addView(Style.heading(activity, mod.getString("name")));
        addDetail(texts, mod.getString("detail"), Style.TEXT_MUTED);
        addDetail(texts, mod.getString("status"), Style.WARNING);
        row.addView(texts, new LinearLayout.LayoutParams(0, LayoutParams.WRAP_CONTENT, 1));
        row.addView(SettingViews.toggle(activity, mod.getString("name"), mod.getBoolean("enabled"),
                on -> request(message("enable", "mod", id, "on", on))));
        mods.addView(row, spaced(mods.getChildCount() == 0 ? 0 : 20));
        addSettings(mod.getJSONArray("settings"));
    }

    private void addDetail(LinearLayout parent, String text, int color) {
        if (!text.isEmpty()) {
            parent.addView(Style.text(activity, text, 14, color));
        }
    }

    private void addSettings(JSONArray settings) throws JSONException {
        for (int i = 0; i < settings.length(); i++) {
            JSONObject setting = settings.getJSONObject(i);
            String category = setting.getString("category");
            String entry = setting.getString("entry");
            LinearLayout.LayoutParams params = spaced(6);
            params.setMarginStart(dp(16));
            mods.addView(SettingViews.create(activity, setting,
                    value -> request(message("set", "category", category, "entry", entry, "value", value))), params);
        }
    }

    private void showLog(JSONArray lines) throws JSONException {
        SpannableStringBuilder text = new SpannableStringBuilder();
        for (int i = 0; i < lines.length(); i++) {
            JSONObject line = lines.getJSONObject(i);
            String level = line.getString("level");
            int start = text.length();
            text.append(line.getString("text")).append('\n');
            if (!level.equals("Info")) {
                int color = level.equals("Error") ? Style.ERROR : Style.WARNING;
                text.setSpan(new ForegroundColorSpan(color), start, text.length(), Spanned.SPAN_EXCLUSIVE_EXCLUSIVE);
            }
        }
        log.setText(text);
    }

    private void open() {
        focusBeforeOpening = activity.getCurrentFocus();
        panel.getLayoutParams().width = Math.min(dp(MAX_PANEL_WIDTH), getWidth());
        Style.show(panel, true);
        Style.show(button, false);
        // Touching the game beside the panel closes it.
        setOnClickListener(view -> close());
        requestFocus();
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            backButton = BackButton.take(activity, this::close);
        }
        select(false);
    }

    private void close() {
        Style.show(panel, false);
        if (backButton != null) {
            backButton.run();
            backButton = null;
        }
        setOnClickListener(null);
        setClickable(false);
        setButtonHidden(buttonHidden);
        SettingViews.hideKeyboard(this);
        if (focusBeforeOpening != null) {
            focusBeforeOpening.requestFocus();
        }
    }

    private void select(boolean showLog) {
        Style.show(modsPage, !showLog);
        Style.show(logPage, showLog);
        modsTab.setBackground(Style.outlined(activity, showLog ? Style.BACKGROUND : Style.SELECTED));
        logTab.setBackground(Style.outlined(activity, showLog ? Style.SELECTED : Style.BACKGROUND));
        modsTab.setSelected(!showLog);
        logTab.setSelected(showLog);
        request(message("refresh"));
        if (showLog) {
            logPage.postDelayed(() -> logPage.fullScroll(FOCUS_DOWN), 100);
        }
    }

    private void request(JSONObject message) {
        if (!ModMenu.send(message)) {
            mods.removeAllViews();
            mods.addView(Style.text(activity, "StarryLoader isn't running.", 15, Style.WARNING));
        }
    }

    private void copyLog() {
        activity.getSystemService(ClipboardManager.class)
                .setPrimaryClip(ClipData.newPlainText("StarryLoader log", log.getText().toString()));
    }

    private boolean isOpen() {
        return panel.getVisibility() == VISIBLE;
    }

    /** Android 12 sends the back button as a key. Later versions use {@link BackButton}. */
    @Override
    public boolean dispatchKeyEvent(KeyEvent event) {
        if (!isOpen() || event.getKeyCode() != KeyEvent.KEYCODE_BACK) {
            return super.dispatchKeyEvent(event);
        }
        if (event.getAction() == KeyEvent.ACTION_UP) {
            close();
        }
        return true;
    }

    @Override
    public WindowInsets onApplyWindowInsets(WindowInsets insets) {
        // Keeps the panel's content out from under a camera hole.
        int cutout = insets.getInsets(WindowInsets.Type.displayCutout()).right;
        panel.setPadding(dp(16), dp(12), dp(16) + cutout, 0);
        return insets;
    }

    @Override
    protected void onLayout(boolean changed, int left, int top, int right, int bottom) {
        super.onLayout(changed, left, top, right, bottom);
        if (changed) {
            buttonPlace.restore(right - left, bottom - top, 0.5f, 0);
        }
    }

    static JSONObject message(String action, Object... values) {
        JSONObject message = new JSONObject();
        try {
            message.put("action", action);
            for (int i = 0; i < values.length; i += 2) {
                message.put((String) values[i], values[i + 1]);
            }
        } catch (JSONException e) {
            throw new IllegalArgumentException(e);
        }
        return message;
    }

    private ScrollView page(LinearLayout content) {
        ScrollView page = new ScrollView(activity);
        content.setPadding(0, dp(4), 0, dp(16));
        page.addView(content);
        LinearLayout.LayoutParams params = new LinearLayout.LayoutParams(LayoutParams.MATCH_PARENT, 0, 1);
        params.topMargin = dp(12);
        panel.addView(page, params);
        return page;
    }

    private LinearLayout column() {
        LinearLayout column = new LinearLayout(activity);
        column.setOrientation(LinearLayout.VERTICAL);
        return column;
    }

    private LinearLayout.LayoutParams spaced(int gap) {
        LinearLayout.LayoutParams params =
                new LinearLayout.LayoutParams(LayoutParams.MATCH_PARENT, LayoutParams.WRAP_CONTENT);
        params.topMargin = dp(gap);
        return params;
    }

    private void addAfterGap(LinearLayout bar, View view) {
        LinearLayout.LayoutParams params =
                new LinearLayout.LayoutParams(LayoutParams.WRAP_CONTENT, LayoutParams.WRAP_CONTENT);
        params.setMarginStart(dp(8));
        bar.addView(view, params);
    }

    private int dp(float value) {
        return Style.dp(getContext(), value);
    }
}
