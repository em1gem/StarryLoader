package starry.bootstrap;

import android.app.AlertDialog;
import android.content.Context;
import android.content.res.ColorStateList;
import android.text.InputType;
import android.view.Gravity;
import android.view.View;
import android.view.inputmethod.EditorInfo;
import android.view.inputmethod.InputMethodManager;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.Switch;
import java.util.function.Consumer;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

/** One control for each kind of setting. */
final class SettingViews {

    private static final int[][] SWITCH_STATES = {{android.R.attr.state_checked}, {}};

    private SettingViews() {
    }

    static View create(Context context, JSONObject setting, Consumer<String> onChange) throws JSONException {
        String name = setting.getString("name");
        String value = setting.getString("value");
        LinearLayout row = new LinearLayout(context);
        row.setGravity(Gravity.CENTER_VERTICAL);
        row.setMinimumHeight(Style.dp(context, 48));
        LinearLayout texts = new LinearLayout(context);
        texts.setOrientation(LinearLayout.VERTICAL);
        texts.addView(Style.text(context, name, 15, Style.TEXT));
        if (!setting.isNull("description")) {
            texts.addView(Style.text(context, setting.getString("description"), 13, Style.TEXT_MUTED));
        }
        row.addView(texts, new LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1));

        switch (setting.getString("kind")) {
            case "switch":
                row.addView(toggle(context, name, Boolean.parseBoolean(value), on -> onChange.accept(on.toString())));
                break;
            case "choice":
                row.addView(choice(context, name, value, setting.getJSONArray("options"), onChange));
                break;
            case "text":
                addField(row, field(context, name, value, InputType.TYPE_CLASS_TEXT, onChange), 200);
                break;
            case "whole":
                addField(row, field(context, name, value,
                        InputType.TYPE_CLASS_NUMBER | InputType.TYPE_NUMBER_FLAG_SIGNED, onChange), 96);
                break;
            case "decimal":
                addField(row, field(context, name, value, InputType.TYPE_CLASS_NUMBER
                        | InputType.TYPE_NUMBER_FLAG_SIGNED | InputType.TYPE_NUMBER_FLAG_DECIMAL, onChange), 96);
                break;
            default:
                row.addView(Style.text(context, "Only in Preferences.json", 13, Style.TEXT_MUTED));
        }
        return row;
    }

    static Switch toggle(Context context, String name, boolean on, Consumer<Boolean> onChange) {
        Switch view = new Switch(context);
        view.setContentDescription(name);
        view.setMinHeight(Style.dp(context, 48));
        view.setThumbTintList(new ColorStateList(SWITCH_STATES, new int[] {Style.ACCENT, Style.TEXT_MUTED}));
        view.setTrackTintList(new ColorStateList(SWITCH_STATES, new int[] {Style.ACCENT, Style.OUTLINE}));
        view.setChecked(on);
        view.setOnCheckedChangeListener((button, checked) -> onChange.accept(checked));
        return view;
    }

    static void hideKeyboard(View view) {
        view.getContext().getSystemService(InputMethodManager.class).hideSoftInputFromWindow(view.getWindowToken(), 0);
    }

    private static Button choice(Context context, String name, String value, JSONArray options, Consumer<String> onChange)
            throws JSONException {
        String[] names = new String[options.length()];
        for (int i = 0; i < names.length; i++) {
            names[i] = options.getString(i);
        }
        Button button = Style.button(context, value, () -> { });
        button.setContentDescription(name + ": " + value);
        button.setOnClickListener(view -> new AlertDialog.Builder(context, android.R.style.Theme_DeviceDefault_Dialog_Alert)
                .setTitle(name)
                .setItems(names, (dialog, index) -> {
                    button.setText(names[index]);
                    button.setContentDescription(name + ": " + names[index]);
                    onChange.accept(names[index]);
                })
                .show());
        return button;
    }

    private static EditText field(Context context, String name, String value, int type, Consumer<String> onChange) {
        EditText field = new EditText(context);
        field.setText(value);
        field.setTextSize(15);
        field.setTextColor(Style.TEXT);
        field.setBackgroundTintList(ColorStateList.valueOf(Style.OUTLINE));
        field.setInputType(type);
        field.setSingleLine();
        field.setContentDescription(name);
        field.setImeOptions(EditorInfo.IME_ACTION_DONE);
        String[] sent = {value};
        Runnable send = () -> {
            String text = field.getText().toString();
            if (!text.equals(sent[0])) {
                sent[0] = text;
                onChange.accept(text);
            }
        };
        field.setOnEditorActionListener((view, action, event) -> {
            hideKeyboard(field);
            field.clearFocus();
            return true;
        });
        field.setOnFocusChangeListener((view, focused) -> {
            if (!focused) {
                send.run();
            }
        });
        return field;
    }

    private static void addField(LinearLayout row, EditText field, int width) {
        row.addView(field, new LinearLayout.LayoutParams(
                Style.dp(row.getContext(), width), LinearLayout.LayoutParams.WRAP_CONTENT));
    }
}
