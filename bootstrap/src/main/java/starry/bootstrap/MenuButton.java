package starry.bootstrap;

import android.annotation.SuppressLint;
import android.content.Context;
import android.content.SharedPreferences;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.view.MotionEvent;
import android.view.View;
import android.view.ViewConfiguration;

/** The star that opens the mod menu. It can be dragged to where it doesn't cover the game's own buttons. */
@SuppressLint("ViewConstructor")
final class MenuButton extends View {

    private static final int POINTS = 5;
    private static final float INNER_RADIUS = 0.45f;

    private final Paint fill = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint line = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path star = new Path();
    private final SharedPreferences position;
    private final int touchSlop;

    private float downX;
    private float downY;
    private float startX;
    private float startY;
    private boolean dragging;

    MenuButton(Context context) {
        super(context);
        position = context.getSharedPreferences("starryloader-menu", Context.MODE_PRIVATE);
        touchSlop = ViewConfiguration.get(context).getScaledTouchSlop();
        fill.setColor(Style.BACKGROUND);
        line.setColor(Style.ACCENT);
        line.setStrokeJoin(Paint.Join.ROUND);
        setAlpha(0.75f);
        setContentDescription("Mod menu");
    }

    /** The position is kept as a share of the free space, so it also fits when the screen's size changes. */
    void place(int parentWidth, int parentHeight) {
        move(position.getFloat("x", 0.5f) * (parentWidth - getWidth()), position.getFloat("y", 0f) * (parentHeight - getHeight()));
    }

    private void move(float x, float y) {
        setX(x);
        setY(y);
        // Android leaves out the parts of the window where it last saw nothing but the game.
        getParent().requestTransparentRegion(this);
    }

    @Override
    protected void onSizeChanged(int width, int height, int oldWidth, int oldHeight) {
        float radius = width * 0.24f;
        star.reset();
        for (int i = 0; i < 2 * POINTS; i++) {
            double angle = Math.PI * i / POINTS - Math.PI / 2;
            float distance = i % 2 == 0 ? radius : radius * INNER_RADIUS;
            float x = width / 2f + (float) Math.cos(angle) * distance;
            float y = height / 2f + (float) Math.sin(angle) * distance;
            if (i == 0) {
                star.moveTo(x, y);
            } else {
                star.lineTo(x, y);
            }
        }
        star.close();
    }

    @Override
    protected void onDraw(Canvas canvas) {
        float centre = getWidth() / 2f;
        float radius = getWidth() * 0.38f;
        canvas.drawCircle(centre, centre, radius, fill);
        line.setStyle(Paint.Style.STROKE);
        line.setStrokeWidth(getWidth() * 0.03f);
        canvas.drawCircle(centre, centre, radius, line);
        line.setStyle(Paint.Style.FILL_AND_STROKE);
        canvas.drawPath(star, line);
    }

    @Override
    public boolean onTouchEvent(MotionEvent event) {
        View parent = (View) getParent();
        switch (event.getActionMasked()) {
            case MotionEvent.ACTION_DOWN:
                downX = event.getRawX();
                downY = event.getRawY();
                startX = getX();
                startY = getY();
                dragging = false;
                return true;
            case MotionEvent.ACTION_MOVE:
                float moveX = event.getRawX() - downX;
                float moveY = event.getRawY() - downY;
                dragging |= Math.hypot(moveX, moveY) > touchSlop;
                if (dragging) {
                    move(limit(startX + moveX, parent.getWidth() - getWidth()),
                            limit(startY + moveY, parent.getHeight() - getHeight()));
                }
                return true;
            case MotionEvent.ACTION_UP:
                if (dragging) {
                    position.edit()
                            .putFloat("x", getX() / Math.max(1, parent.getWidth() - getWidth()))
                            .putFloat("y", getY() / Math.max(1, parent.getHeight() - getHeight()))
                            .apply();
                } else {
                    performClick();
                }
                return true;
            default:
                return true;
        }
    }

    @Override
    public boolean performClick() {
        return super.performClick();
    }

    private static float limit(float value, float max) {
        return Math.max(0, Math.min(value, max));
    }
}
