window.telechargerFichier = (nom, base64, type) => {
    const a = document.createElement('a');
    a.href = `data:${type};base64,${base64}`;
    a.download = nom;
    a.click();
};