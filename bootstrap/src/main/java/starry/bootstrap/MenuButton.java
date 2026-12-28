package starry.bootstrap;

import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.Path;
import android.view.View;

/** The star that opens the mod menu. */
final class MenuButton extends View {

    private static final int POINTS = 5;
    private static final float INNER_RADIUS = 0.45f;

    private final Paint fill = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Paint line = new Paint(Paint.ANTI_ALIAS_FLAG);
    private final Path star = new Path();

    MenuButton(Context context) {
        super(context);
        fill.setColor(Style.BACKGROUND);
        line.setColor(Style.ACCENT);
        line.setStrokeJoin(Paint.Join.ROUND);
        setAlpha(0.75f);
        setContentDescription("Mod menu");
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
}
