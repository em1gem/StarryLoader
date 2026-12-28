package starry.bootstrap;

import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Typeface;
import android.graphics.drawable.Drawable;
import android.graphics.drawable.GradientDrawable;
import android.graphics.drawable.RippleDrawable;
import android.view.Gravity;
import android.view.View;
import android.widget.Button;
import android.widget.TextView;

/** The StarryLoader app's look, in code: a copy can't bring its own resources. */
final class Style {

    static final int BACKGROUND = 0xFF0A1126;
    static final int SELECTED = 0xFF1E1F4D;
    static final int ON = 0xFF0E6E7D;
    static final int OUTLINE = 0xFF6A6FC4;
    static final int TEXT = 0xFFECF7FF;
    static final int TEXT_MUTED = 0xFFAEC1DE;
    static final int ACCENT = 0xFF4FE0E6;
    static final int WARNING = 0xFFFFD27A;
    static final int ERROR = 0xFFFF9BA8;
    private static final int RIPPLE = 0x40B9A4FF;

    private Style() {
    }

    static int dp(Context context, float value) {
        return Math.round(value * context.getResources().getDisplayMetrics().density);
    }

    static TextView text(Context context, String text, float size, int color) {
        TextView view = new TextView(context);
        view.setText(text);
        view.setTextSize(size);
        view.setTextColor(color);
        return view;
    }

    static TextView heading(Context context, String text) {
        TextView view = text(context, text, 17, TEXT);
        view.setTypeface(Typeface.create("sans-serif-medium", Typeface.NORMAL));
        return view;
    }

    static Button button(Context context, String text, Runnable action) {
        Button button = new Button(context);
        button.setText(text);
        button.setTextSize(15);
        button.setTextColor(TEXT);
        button.setAllCaps(false);
        button.setGravity(Gravity.CENTER);
        button.setStateListAnimator(null);
        button.setMinHeight(dp(context, 48));
        button.setMinimumHeight(dp(context, 48));
        button.setMinWidth(0);
        button.setMinimumWidth(0);
        button.setPadding(dp(context, 16), 0, dp(context, 16), 0);
        button.setBackground(outlined(context, BACKGROUND));
        button.setOnClickListener(view -> action.run());
        return button;
    }

    static Drawable outlined(Context context, int fill) {
        GradientDrawable shape = new GradientDrawable();
        shape.setColor(fill);
        shape.setCornerRadius(dp(context, 8));
        shape.setStroke(dp(context, 1), OUTLINE);
        return new RippleDrawable(ColorStateList.valueOf(RIPPLE), shape, null);
    }

    static void show(View view, boolean visible) {
        view.setVisibility(visible ? View.VISIBLE : View.GONE);
    }
}
