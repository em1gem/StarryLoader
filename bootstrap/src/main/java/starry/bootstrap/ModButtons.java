package starry.bootstrap;

import android.content.Context;
import android.view.View;
import android.widget.Button;
import android.widget.FrameLayout;
import java.util.HashSet;
import java.util.LinkedHashMap;
import java.util.Map;
import java.util.Set;
import org.json.JSONArray;
import org.json.JSONException;
import org.json.JSONObject;

/** The buttons that mods put over the game. The managed code sends the whole list whenever something changes. */
final class ModButtons extends FrameLayout {

    // Right of the star, where the game shows nothing during levels.
    private static final float FIRST_X = 0.56f;

    private final Map<Integer, Item> items = new LinkedHashMap<>();

    ModButtons(Context context) {
        super(context);
    }

    void show(JSONArray buttons) throws JSONException {
        Set<Integer> gone = new HashSet<>(items.keySet());
        for (int i = 0; i < buttons.length(); i++) {
            JSONObject button = buttons.getJSONObject(i);
            int id = button.getInt("id");
            gone.remove(id);
            Item item = items.get(id);
            if (item == null) {
                item = add(id, button.getString("key"));
            }
            item.view.setText(button.getString("text"));
            boolean on = button.optBoolean("on");
            if (on != item.on) {
                item.on = on;
                item.view.setBackground(Style.outlined(getContext(), on ? Style.ON : Style.BACKGROUND));
            }
        }
        for (int id : gone) {
            removeView(items.remove(id).view);
        }
    }

    private Item add(int id, String key) {
        Button view = Style.button(getContext(), "", () -> send(id, "tap"));
        view.setAlpha(0.75f);
        Item item = new Item(view, new Draggable(view, key + "/", Draggable.Start.LEAVING_THE_BUTTON));
        item.place.setHoldListener(held -> send(id, held ? "down" : "cancel"));
        items.put(id, item);
        addView(view, new LayoutParams(LayoutParams.WRAP_CONTENT, LayoutParams.WRAP_CONTENT));
        return item;
    }

    private static void send(int id, String change) {
        ModMenu.send(MenuView.message("button", "id", id, "change", change));
    }

    @Override
    protected void onLayout(boolean changed, int left, int top, int right, int bottom) {
        super.onLayout(changed, left, top, right, bottom);
        int gap = Style.dp(getContext(), 8);
        float firstX = FIRST_X * (right - left);
        float x = firstX;
        float y = gap;
        for (Item item : items.values()) {
            View view = item.view;
            if (view.isPressed()) {
                continue;
            }
            if (item.place.hasPlace()) {
                item.place.restore(right - left, bottom - top, 0, 0);
                continue;
            }
            if (x > firstX && x + view.getWidth() > right - left) {
                x = firstX;
                y += view.getHeight() + gap;
            }
            item.place.move(x, y);
            x += view.getWidth() + gap;
        }
    }

    private static final class Item {
        final Button view;
        final Draggable place;
        boolean on;

        Item(Button view, Draggable place) {
            this.view = view;
            this.place = place;
        }
    }
}
