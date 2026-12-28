package starry.bootstrap;

import android.content.Context;
import android.content.SharedPreferences;
import android.view.MotionEvent;
import android.view.View;
import android.view.ViewConfiguration;

/** Lets the player drag a button to where it doesn't cover the game's own, and remembers the place. */
final class Draggable implements View.OnTouchListener {

    /** What it takes to move a button instead of pressing it. */
    enum Start {
        ANY_MOVE,
        /** For buttons that can be held, so that a finger that wobbles doesn't move them. */
        LEAVING_THE_BUTTON,
    }

    interface HoldListener {
        void onHeld(boolean held);
    }

    private final View view;
    private final String key;
    private final Start start;
    private final SharedPreferences places;
    private final int touchSlop;
    private HoldListener holdListener = held -> { };

    private float downX;
    private float downY;
    private float startX;
    private float startY;
    private boolean dragging;

    Draggable(View view, String key, Start start) {
        this.view = view;
        this.key = key;
        this.start = start;
        places = view.getContext().getSharedPreferences("starryloader-menu", Context.MODE_PRIVATE);
        touchSlop = ViewConfiguration.get(view.getContext()).getScaledTouchSlop();
        view.setOnTouchListener(this);
    }

    void setHoldListener(HoldListener listener) {
        holdListener = listener;
    }

    boolean hasPlace() {
        return places.contains(key + "x");
    }

    /** Places are kept as a share of the free space, so they also fit when the screen's size changes. */
    void restore(int parentWidth, int parentHeight, float defaultX, float defaultY) {
        move(places.getFloat(key + "x", defaultX) * (parentWidth - view.getWidth()),
                places.getFloat(key + "y", defaultY) * (parentHeight - view.getHeight()));
    }

    void move(float x, float y) {
        view.setX(x);
        view.setY(y);
        // Android leaves out the parts of the window where it last saw nothing but the game.
        view.getParent().requestTransparentRegion(view);
    }

    @Override
    public boolean onTouch(View touched, MotionEvent event) {
        View parent = (View) view.getParent();
        switch (event.getActionMasked()) {
            case MotionEvent.ACTION_DOWN:
                downX = event.getRawX();
                downY = event.getRawY();
                startX = view.getX();
                startY = view.getY();
                dragging = false;
                view.setPressed(true);
                holdListener.onHeld(true);
                break;
            case MotionEvent.ACTION_MOVE:
                float moveX = event.getRawX() - downX;
                float moveY = event.getRawY() - downY;
                if (!dragging && startsDrag(event, moveX, moveY)) {
                    dragging = true;
                    view.setPressed(false);
                    holdListener.onHeld(false);
                }
                if (dragging) {
                    move(limit(startX + moveX, parent.getWidth() - view.getWidth()),
                            limit(startY + moveY, parent.getHeight() - view.getHeight()));
                }
                break;
            case MotionEvent.ACTION_UP:
                view.setPressed(false);
                if (dragging) {
                    places.edit()
                            .putFloat(key + "x", view.getX() / Math.max(1, parent.getWidth() - view.getWidth()))
                            .putFloat(key + "y", view.getY() / Math.max(1, parent.getHeight() - view.getHeight()))
                            .apply();
                } else {
                    view.performClick();
                }
                break;
            case MotionEvent.ACTION_CANCEL:
                view.setPressed(false);
                holdListener.onHeld(false);
                break;
            default:
                break;
        }
        return true;
    }

    private boolean startsDrag(MotionEvent event, float moveX, float moveY) {
        if (start == Start.ANY_MOVE) {
            return Math.hypot(moveX, moveY) > touchSlop;
        }
        return event.getX() < 0 || event.getY() < 0 || event.getX() > view.getWidth() || event.getY() > view.getHeight();
    }

    private static float limit(float value, float max) {
        return Math.max(0, Math.min(value, max));
    }
}
