// Shows the config JSON in the Save config dialog. Kept in a file (not inline) so the
// Content-Security-Policy can allow scripts from this site only.
function showJson(json) {
    const formatter = new JSONFormatter(JSON.parse(json), 1, { theme: 'dark' });
    const container = document.getElementById("jsonContainer");
    container.innerHTML = '';
    container.appendChild(formatter.render());
}
