package com.hishare.mobile;

import java.util.ArrayList;
import java.util.List;

/** 对 native `poll()` 的薄封装，把 JSON 拆成好用的对象。 */
final class Bridge {
    private Bridge() {}

    static final class Peer {
        String id = "";
        String name = "";
        String host = "";
        int port = 0;
        String kind = "";
        boolean online = false;
        boolean accepts = false;
        long idleMs = 0;
        String shortId = "";

        String subtitle() {
            StringBuilder sb = new StringBuilder();
            String kindText = kindText();
            if (!kindText.isEmpty()) {
                sb.append(kindText);
            }
            if (!host.isEmpty()) {
                if (sb.length() > 0) {
                    sb.append(" · ");
                }
                sb.append(host);
            }
            // 离线优先说清楚：设备刚关掉分享时 accepts 可能还是上次的 true，
            // 光看它能点却发不出去，比直接写「离线」更误导。
            if (!online) {
                if (sb.length() > 0) {
                    sb.append(" · ");
                }
                sb.append("离线");
            } else if (!accepts) {
                if (sb.length() > 0) {
                    sb.append(" · ");
                }
                sb.append("未打开分享");
            }
            return sb.toString();
        }

        /** 只有既在线又愿意接收，才值得给一个可点的发送入口。 */
        boolean canSend() {
            return online && accepts && port > 0;
        }

        /** 协议里 type 字段翻译成人话；对端不给就空着，别把英文塞给用户看。 */
        String kindText() {
            switch (kind) {
                case "phone":
                    return "手机";
                case "tablet":
                    return "平板";
                case "computer":
                    return "电脑";
                default:
                    return "";
            }
        }

        /**
         * 列表左侧的类型图标。
         *
         * <p>以前用的是 emoji（💻📱📟）：鸿蒙自带字体会把 💻 画成 MacBook、
         * 📱 画成 iPhone，用户看到的「MAC 图标」「iPhone 图标」就是它们。
         * 现在换成自绘的矢量图，各平台都是同一副样子。
         */
        int iconRes() {
            switch (kind) {
                case "phone":
                    return R.drawable.device_phone;
                case "tablet":
                    return R.drawable.device_tablet;
                case "computer":
                    return R.drawable.device_pc;
                default:
                    return R.drawable.device_unknown;
            }
        }
    }

    static final class Event {
        String kind = "";
        String text = "";
    }

    static final class Snapshot {
        final List<Event> events = new ArrayList<>();
        final List<Peer> peers = new ArrayList<>();
        int active = 0;
    }

    /** 解析 `poll()` 的返回；任何异常都退化成空快照，不让 UI 崩。 */
    static Snapshot poll() {
        Snapshot out = new Snapshot();
        String raw;
        try {
            raw = NativeBridge.nativePoll();
        } catch (Throwable t) {
            return out;
        }
        try {
            org.json.JSONObject obj = new org.json.JSONObject(raw);
            org.json.JSONArray evs = obj.optJSONArray("events");
            if (evs != null) {
                for (int i = 0; i < evs.length(); i++) {
                    // native 侧每个事件是一段 JSON 文本（数组元素是字符串，
                    // 不是对象），所以要先取字符串再解析一次。
                    org.json.JSONObject e = null;
                    Object item = evs.opt(i);
                    if (item instanceof org.json.JSONObject) {
                        e = (org.json.JSONObject) item;
                    } else if (item != null) {
                        try {
                            e = new org.json.JSONObject(item.toString());
                        } catch (Exception ignored) {
                        }
                    }
                    if (e == null) {
                        continue;
                    }
                    Event ev = new Event();
                    ev.kind = e.optString("kind", "");
                    ev.text = e.optString("text", "");
                    out.events.add(ev);
                }
            }
            out.peers.addAll(parsePeers(obj.optJSONArray("peers")));
            out.active = obj.optInt("active", 0);
        } catch (Exception ignored) {
        }
        return out;
    }

    static List<Peer> parsePeers(org.json.JSONArray arr) {
        List<Peer> out = new ArrayList<>();
        if (arr == null) {
            return out;
        }
        for (int i = 0; i < arr.length(); i++) {
            org.json.JSONObject o = arr.optJSONObject(i);
            if (o == null) {
                continue;
            }
            Peer p = new Peer();
            p.id = o.optString("id", "");
            p.name = o.optString("name", "");
            p.host = o.optString("host", "");
            p.port = o.optInt("port", 0);
            p.kind = o.optString("kind", "");
            p.online = o.optBoolean("online", false);
            p.accepts = o.optBoolean("accepts", false);
            p.idleMs = o.optLong("idleMs", 0);
            p.shortId = o.optString("shortId", "");
            if (p.name.isEmpty()) {
                p.name = p.host;
            }
            out.add(p);
        }
        return out;
    }

    static List<Peer> peers() {
        try {
            return parsePeers(new org.json.JSONArray(NativeBridge.nativePeers()));
        } catch (Throwable t) {
            return new ArrayList<>();
        }
    }
}


