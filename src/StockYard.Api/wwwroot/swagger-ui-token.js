/*
 * Swagger UI 顶部令牌输入框。
 * 由 Program.cs 中 UseSwaggerUI(...).InjectJavascript 注入，随 API 一起发布。
 *
 * 为什么需要它：Swagger UI 自带的 Authorize 入口只是右上角一个很小的按钮，
 * 第三方联调时经常找不到，误以为「没有地方填 token」。这里在页面顶部放一个
 * 常驻输入框，填入后调用 Swagger UI 自己的 authActions.authorize，
 * 之后所有 Try it out 请求都会自动带上 Authorization: Bearer <token>。
 *
 * 不依赖注入脚本的加载顺序：轮询等 window.ui 就绪后再挂载。
 */
(function () {
    'use strict';

    var STORAGE_KEY = 'stockyard.swagger.token';
    var SCHEME = 'Bearer';

    function el(tag, css, text) {
        var node = document.createElement(tag);
        if (css) node.setAttribute('style', css);
        if (text) node.textContent = text;
        return node;
    }

    function buttonStyle(bg, border) {
        return [
            'padding:7px 16px', 'border:1px solid ' + border, 'border-radius:4px',
            'background:' + bg, 'color:#fff', 'cursor:pointer', 'font-size:13px',
            'white-space:nowrap'
        ].join(';');
    }

    function mount(ui) {
        if (document.getElementById('sy-token-bar')) return true;

        var bar = el('div', [
            'position:sticky', 'top:0', 'z-index:9999',
            'display:flex', 'align-items:center', 'gap:10px', 'flex-wrap:wrap',
            'padding:10px 16px', 'background:#fff8e6',
            'border-bottom:2px solid #e0a92b',
            'font:14px/1.5 -apple-system,BlinkMacSystemFont,"Segoe UI","Microsoft YaHei",sans-serif',
            'color:#3a2f10', 'box-shadow:0 2px 6px rgba(0,0,0,.08)'
        ].join(';'));
        bar.id = 'sy-token-bar';

        var input = el('input', [
            'flex:1', 'min-width:260px', 'max-width:760px', 'padding:7px 10px',
            'border:1px solid #d8b45a', 'border-radius:4px', 'background:#fff',
            'color:#222', 'font:13px/1.4 Consolas,"Courier New",monospace'
        ].join(';'));
        input.id = 'sy-token-input';
        input.type = 'text';
        input.placeholder = '粘贴 data.token 后点「应用」';
        input.autocomplete = 'off';
        input.spellcheck = false;

        var status = el('span', 'font-size:12px;color:#7a6a45;white-space:nowrap;');
        status.id = 'sy-token-status';

        var applyBtn = el('button', buttonStyle('#c8860d', '#a9700a'), '应用');
        var clearBtn = el('button', buttonStyle('#8a8375', '#736d61'), '清除');

        function setStatus(text, color) {
            status.textContent = text;
            status.setAttribute('style', 'font-size:12px;white-space:nowrap;color:' + color + ';');
        }

        function authorize(raw) {
            // 兼容用户直接粘贴 "Bearer xxx" 的情况；Swagger UI 会自己补 Bearer 前缀。
            var token = (raw || '').trim().replace(/^Bearer\s+/i, '');
            if (!token) return false;

            // 必须带 schema：Swagger UI 的 auth reducer 只把
            // schema.type 为 "http"/"apiKey" 的条目写进 authorized。
            // 少了它，authorize 会静默失败，页面看着填了 token，实际请求仍是 401。
            // scheme 名 "Bearer" 必须与 Program.cs 里 AddSecurityDefinition 的 key 一致。
            ui.authActions.authorize({
                Bearer: {
                    value: token,
                    schema: {
                        type: 'http',
                        scheme: 'bearer',
                        name: 'Authorization',
                        in: 'header'
                    }
                }
            });
            return true;
        }

        applyBtn.onclick = function () {
            if (authorize(input.value)) {
                try { localStorage.setItem(STORAGE_KEY, input.value.trim()); } catch (e) { /* 隐私模式忽略 */ }
                setStatus('已应用：所有 Try it out 请求自动带令牌', '#1b7f3b');
            } else {
                setStatus('请先填入令牌', '#b42318');
            }
        };

        clearBtn.onclick = function () {
            ui.authActions.logout([SCHEME]);
            input.value = '';
            try { localStorage.removeItem(STORAGE_KEY); } catch (e) { /* 忽略 */ }
            setStatus('已清除', '#7a6a45');
        };

        input.onkeydown = function (e) {
            if (e.key === 'Enter') applyBtn.click();
        };

        bar.appendChild(el('strong', 'white-space:nowrap;', 'JWT 令牌'));
        bar.appendChild(input);
        bar.appendChild(applyBtn);
        bar.appendChild(clearBtn);
        bar.appendChild(status);
        bar.appendChild(el('span', 'color:#7a6a45;font-size:12px;',
            'POST /api/auth/login 返回的 data.token'));
        document.body.insertBefore(bar, document.body.firstChild);

        // 刷新页面回填：与 Swagger UI 自带的 persistAuthorization 互相独立，
        // 这一份只用于让输入框显示当前值，避免「其实已授权但输入框是空的」的误导。
        var saved = '';
        try { saved = localStorage.getItem(STORAGE_KEY) || ''; } catch (e) { /* 忽略 */ }
        if (saved) {
            input.value = saved;
            authorize(saved);
            setStatus('已恢复上次令牌', '#1b7f3b');
        } else {
            setStatus('未应用', '#7a6a45');
        }
        return true;
    }

    var tries = 0;
    var timer = setInterval(function () {
        tries++;
        if (window.ui && window.ui.authActions && mount(window.ui)) {
            clearInterval(timer);
        } else if (tries > 100) {
            clearInterval(timer); // 10 秒还没就绪就不等了，避免定时器常驻
        }
    }, 100);
})();
