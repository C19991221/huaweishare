package com.hishare.mobile;

import android.content.Context;
import android.database.Cursor;
import android.net.Uri;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.ArrayList;
import java.util.List;

/** 发送动作的落地实现：把 URI 变成真实路径，再交给 native。 */
final class Transfer {
    interface Callback {
        void onDone(boolean ok, String message);
    }

    private Transfer() {}

    /**
     * 在后台线程执行发送。`uris` 会先被复制到缓存目录——native 只认真实路径。
     */
    static void sendFiles(Context context, Bridge.Peer peer, List<Uri> uris, Callback cb) {
        Context app = context.getApplicationContext();
        new Thread(() -> {
            List<File> files = new ArrayList<>();
            for (Uri uri : uris) {
                File f = materialize(app, uri);
                if (f != null) {
                    files.add(f);
                }
            }
            if (files.isEmpty()) {
                cb.onDone(false, "没能读取到文件");
                return;
            }
            StringBuilder sb = new StringBuilder();
            for (File f : files) {
                if (sb.length() > 0) {
                    sb.append('\n');
                }
                sb.append(f.getAbsolutePath());
            }
            String reply;
            try {
                reply = NativeBridge.nativeSend(peer.host, peer.port, sb.toString());
            } catch (Throwable t) {
                cb.onDone(false, "发送调用失败：" + t);
                return;
            }
            boolean ok = false;
            String err = "未知错误";
            try {
                org.json.JSONObject o = new org.json.JSONObject(reply);
                ok = o.optBoolean("ok");
                err = o.optString("error", "未知错误");
            } catch (Exception ignored) {
            }
            cb.onDone(ok, ok ? "已开始发送 " + files.size() + " 个文件" : err);
        }, "hishare-send").start();
    }

    /**
     * 打开 content:// 的输入流。
     *
     * <p>系统分享过来的一般带 FLAG_GRANT_READ_URI_PERMISSION，直接开就行；
     * 但用 adb / 第三方工具构造的 Intent 常常没有这个 flag，MediaStore 之外
     * 的 provider 会抛 SecurityException。那种情况下退一步按 `_data` 列取真实
     * 路径直接读——读得到就读，读不到再抛。
     */
    private static InputStream open(Context context, Uri uri) throws Exception {
        try {
            InputStream in = context.getContentResolver().openInputStream(uri);
            if (in != null) {
                return in;
            }
        } catch (Exception e) {
            android.util.Log.w("Transfer", "openInputStream 失败，尝试按路径读: " + e);
        }
        String path = pathOf(context, uri);
        if (path != null) {
            File f = new File(path);
            if (f.isFile() && f.canRead()) {
                return new FileInputStream(f);
            }
        }
        throw new java.io.FileNotFoundException("无法读取 " + uri);
    }

    /** 从 MediaStore 的 `_data` 列取真实路径；拿不到返回 null。 */
    private static String pathOf(Context context, Uri uri) {
        android.database.Cursor c = null;
        try {
            c = context.getContentResolver().query(
                    uri, new String[]{android.provider.MediaStore.MediaColumns.DATA}, null, null, null);
            if (c != null && c.moveToFirst()) {
                return c.getString(0);
            }
        } catch (Exception ignored) {
        } finally {
            if (c != null) {
                c.close();
            }
        }
        return null;
    }

    /**
     * 把 content:// 复制到缓存目录并返回本地文件。
     *
     * <p>native 侧只吃绝对路径，而分享进来的一律是 content URI，所以必须先落地。
     * file:// 只有在应用自己读得到时才直接用——Android 10 起分区存储，
     * 应用没有 READ_EXTERNAL_STORAGE 就碰不到 /sdcard 上的任意文件。
     */
    private static File materialize(Context context, Uri uri) {
        if (uri == null) {
            android.util.Log.w("Transfer", "materialize: uri is null");
            return null;
        }
        android.util.Log.i("Transfer", "materialize: " + uri);
        if ("file".equals(uri.getScheme())) {
            String path = uri.getPath();
            if (path != null) {
                File f = new File(path);
                android.util.Log.i("Transfer", "file:// isFile=" + f.isFile()
                        + " canRead=" + f.canRead() + " len=" + f.length());
                if (f.isFile() && f.canRead()) {
                    return f;
                }
            }
        }
        String name = displayName(context, uri);
        File dir = new File(context.getCacheDir(), "outgoing");
        //noinspection ResultOfMethodCallIgnored
        dir.mkdirs();
        File out = unique(new File(dir, name));
        try (InputStream in = open(context, uri);
             OutputStream os = new FileOutputStream(out)) {
            if (in == null) {
                return null;
            }
            byte[] buf = new byte[64 * 1024];
            int n;
            while ((n = in.read(buf)) > 0) {
                os.write(buf, 0, n);
            }
            os.flush();
            return out;
        } catch (Exception e) {
            //noinspection ResultOfMethodCallIgnored
            out.delete();
            return null;
        }
    }

    private static File unique(File target) {
        if (!target.exists()) {
            return target;
        }
        String name = target.getName();
        int dot = name.lastIndexOf('.');
        String base = dot > 0 ? name.substring(0, dot) : name;
        String ext = dot > 0 ? name.substring(dot) : "";
        for (int i = 1; i < 1000; i++) {
            File f = new File(target.getParentFile(), base + " (" + i + ")" + ext);
            if (!f.exists()) {
                return f;
            }
        }
        return target;
    }

    private static String displayName(Context context, Uri uri) {
        String name = null;
        try (Cursor c = context.getContentResolver()
                .query(uri, new String[]{OpenableColumns.DISPLAY_NAME}, null, null, null)) {
            if (c != null && c.moveToFirst()) {
                int idx = c.getColumnIndex(OpenableColumns.DISPLAY_NAME);
                if (idx >= 0) {
                    name = c.getString(idx);
                }
            }
        } catch (Exception ignored) {
        }
        if (name == null || name.trim().isEmpty()) {
            name = "shared_" + System.currentTimeMillis();
        }
        // 文件名里的路径分隔符会让 native 建出奇怪的目录，统一替换掉。
        return name.replace('/', '_').replace('\\', '_').trim();
    }
}


