export default {
  extends: ["@commitlint/config-conventional"],
  rules: {
    "subject-case": [0],
    "body-empty": [2, "never"],
    "body-leading-blank": [2, "always"],
  },
};
